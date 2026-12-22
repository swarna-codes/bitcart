using BitCart.Api.Data;
using BitCart.Api.Dtos;
using BitCart.Api.Models;
using BitCart.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BitCart.Tests.Services;

public class OrderServiceTests
{
    private static (BitCartDbContext Db, SqliteConnection Connection)
        CreateDatabase()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<BitCartDbContext>()
            .UseSqlite(connection)
            .Options;

        var db = new BitCartDbContext(options);
        db.Database.EnsureCreated();

        return (db, connection);
    }

    private static OrderService CreateService(BitCartDbContext db)
    {
        var cartService = new CartService(db);
        return new OrderService(db, cartService);
    }

    // TEST 1: Cart does not exist
    [Fact]
    public async Task PlaceOrder_CartNotFound_ThrowsException()
    {
        var (db, connection) = CreateDatabase();
        using (connection)
        using (db)
        {
            var service = CreateService(db);

            var request = new PlaceOrderRequest(
                Guid.NewGuid(),
                "invalid-token"
            );

            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                service.PlaceOrderAsync(request, "user1"));
        }
    }

    // TEST 2: Cart is empty
    [Fact]
    public async Task PlaceOrder_EmptyCart_ThrowsException()
    {
        var (db, connection) = CreateDatabase();
        using (connection)
        using (db)
        {
            var cart = new Cart();
            db.Carts.Add(cart);
            db.SaveChanges();

            var service = CreateService(db);

            var request = new PlaceOrderRequest(
                cart.Id,
                "guest-token"
            );

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.PlaceOrderAsync(request, "user1"));
        }
    }

    // TEST 3: Invalid cart ownership
    [Fact]
    public async Task PlaceOrder_InvalidOwnership_ThrowsException()
    {
        var (db, connection) = CreateDatabase();
        using (connection)
        using (db)
        {
            var product = new Product
            {
                Name = "Laptop",
                Price = 1000
            };

            var cart = new Cart();

            cart.Items.Add(new CartItem
            {
                Product = product,
                Quantity = 1
            });

            db.Carts.Add(cart);
            db.SaveChanges();

            var service = CreateService(db);

            var request = new PlaceOrderRequest(
                cart.Id,
                "wrong-token"
            );

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                service.PlaceOrderAsync(request, "user1"));
        }
    }

    // TEST 4: Successful order creation
    [Fact]
    public async Task PlaceOrder_ValidCart_CreatesOrder()
    {
        var (db, connection) = CreateDatabase();
        using (connection)
        using (db)
        {
            var user = new ApplicationUser
            {
                Id = "user1",
                UserName = "testuser",
                Email = "test@example.com"
            };

            db.Users.Add(user);

            var product = new Product
            {
                Name = "Laptop",
                Price = 1000
            };

            var cart = new Cart
            {
                UserId = user.Id
            };

            cart.Items.Add(new CartItem
            {
                Product = product,
                Quantity = 1
            });

            db.Carts.Add(cart);
            db.SaveChanges();

            var service = CreateService(db);

            var request = new PlaceOrderRequest(
                cart.Id,
                null
            );

            var result = await service.PlaceOrderAsync(request, "user1");

            Assert.NotNull(result);
            Assert.Equal(1000m, result.TotalAmount);
            Assert.Single(result.OrderItems);
        }
    }

    // TEST 5: Multiple products and total calculation
    [Fact]
    public async Task PlaceOrder_MultipleProducts_CalculatesTotal()
    {
        var (db, connection) = CreateDatabase();
        using (connection)
        using (db)
        {
            var user = new ApplicationUser
            {
                Id = "user1",
                UserName = "testuser",
                Email = "test@example.com"
            };

            db.Users.Add(user);

            var cart = new Cart
            {
                UserId = user.Id
            };

            cart.Items.Add(new CartItem
            {
                Product = new Product
                {
                    Name = "Laptop",
                    Price = 1000
                },
                Quantity = 2
            });

            cart.Items.Add(new CartItem
            {
                Product = new Product
                {
                    Name = "Mouse",
                    Price = 50
                },
                Quantity = 3
            });

            db.Carts.Add(cart);
            db.SaveChanges();

            var service = CreateService(db);

            var request = new PlaceOrderRequest(
                cart.Id,
                null
            );

            var result = await service.PlaceOrderAsync(request, "user1");

            Assert.NotNull(result);
            Assert.Equal(2150m, result.TotalAmount);
            Assert.Equal(2, result.OrderItems.Count);
        }
    }

    // TEST 6: Quantity calculation
    [Fact]
    public async Task PlaceOrder_QuantityGreaterThanOne_CalculatesCorrectTotal()
    {
        var (db, connection) = CreateDatabase();
        using (connection)
        using (db)
        {
            var user = new ApplicationUser
            {
                Id = "user1",
                UserName = "testuser",
                Email = "test@example.com"
            };

            db.Users.Add(user);

            var cart = new Cart
            {
                UserId = user.Id
            };

            cart.Items.Add(new CartItem
            {
                Product = new Product
                {
                    Name = "Keyboard",
                    Price = 200
                },
                Quantity = 3
            });

            db.Carts.Add(cart);
            db.SaveChanges();

            var service = CreateService(db);

            var request = new PlaceOrderRequest(
                cart.Id,
                null
            );

            var result = await service.PlaceOrderAsync(request, "user1");

            Assert.NotNull(result);
            Assert.Equal(600m, result.TotalAmount);
            Assert.Equal(3, result.OrderItems.Single().Quantity);
        }
    }

    // TEST 7: Cart cleared after order
    [Fact]
    public async Task PlaceOrder_Success_ClearsCart()
    {
        var (db, connection) = CreateDatabase();
        using (connection)
        using (db)
        {
            var user = new ApplicationUser
            {
                Id = "user1",
                UserName = "testuser",
                Email = "test@example.com"
            };

            db.Users.Add(user);

            var cart = new Cart
            {
                UserId = user.Id
            };

            cart.Items.Add(new CartItem
            {
                Product = new Product
                {
                    Name = "Monitor",
                    Price = 500
                },
                Quantity = 1
            });

            db.Carts.Add(cart);
            db.SaveChanges();

            var service = CreateService(db);

            await service.PlaceOrderAsync(
                new PlaceOrderRequest(cart.Id, null),
                "user1"
            );

            db.ChangeTracker.Clear();

            var savedCart = db.Carts
                .Include(c => c.Items)
                .Single(c => c.Id == cart.Id);

            Assert.Empty(savedCart.Items);
        }
    }

    // TEST 8: Order persisted in database
    [Fact]
    public async Task PlaceOrder_Success_SavesOrder()
    {
        var (db, connection) = CreateDatabase();
        using (connection)
        using (db)
        {
            var user = new ApplicationUser
            {
                Id = "user1",
                UserName = "testuser",
                Email = "test@example.com"
            };

            db.Users.Add(user);

            var cart = new Cart
            {
                UserId = user.Id
            };

            cart.Items.Add(new CartItem
            {
                Product = new Product
                {
                    Name = "Phone",
                    Price = 800
                },
                Quantity = 2
            });

            db.Carts.Add(cart);
            db.SaveChanges();

            var service = CreateService(db);

            await  service.PlaceOrderAsync(
                new PlaceOrderRequest(cart.Id, null),
                "user1"
            );

            db.ChangeTracker.Clear();

            var savedOrder = db.Orders
                .Include(o => o.Items)
                .Single(o => o.CartId == cart.Id);

            Assert.Equal(1600m, savedOrder.TotalAmount);
            Assert.Single(savedOrder.Items);
            Assert.Equal(2, savedOrder.Items.Single().Quantity);
        }
    }
}