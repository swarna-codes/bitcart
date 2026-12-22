using BitCart.Api.Data;
using BitCart.Api.Dtos;
using BitCart.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;

namespace BitCart.Tests
{
    public class CartEndpointsTests
    {
        [Fact]
        public async Task CreateCart_ReturnsCartId()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<BitCartDbContext>();      

            // Act
            var response = await client.PostAsync("/api/carts/", null);

            // Assert
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            var cart = await response.Content.ReadFromJsonAsync<CreateCartResponse>();

            Assert.NotNull(cart);
            Assert.NotEqual(Guid.Empty, cart.CartId);
            Assert.False(string.IsNullOrWhiteSpace(cart.GuestToken));
        }

        [Fact]
        public async Task GetExistingCart_ReturnsCartId()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<BitCartDbContext>();

            db.Carts.Add(new Cart
            {
                UpdatedAt = DateTime.UtcNow,
                Id = Guid.NewGuid(),
                GuestTokenHash = "GuestTokenHash"
            });

            await db.SaveChangesAsync();

            var cart = db.Carts.First();

            // Act
            var response = await client.GetAsync("/api/carts/"+ cart.Id);

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var cartRes = await response.Content.ReadFromJsonAsync<CartResponse>();

            Assert.NotNull(cartRes);
            Assert.NotEqual(Guid.Empty, cartRes.Id);
        }       
        [Fact]
        public async Task AddToCart_ReturnsNotFound()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<BitCartDbContext>();

            // Act
            var response = await client.GetAsync("/api/carts/" + Guid.NewGuid());

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
        [Fact]
        public async Task GetNonExistingCart_WhenCartDoesNotExixts_ReturnsNotFound()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            var items = new List<AddCartItemRequest>
            {
                new(1, 2)
            };

            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<BitCartDbContext>();

            // Act
            var response = await client.PostAsJsonAsync("/api/carts/" + Guid.NewGuid() + "/items", items);

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
        [Fact]
        public async Task AddToCart_DatabaseFailure_Returns500()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<BitCartDbContext>();

            await db.Database.ExecuteSqlRawAsync("DROP TABLE Carts");

            var items = new List<AddCartItemRequest>
    {
        new(1, 2)
    };

            // Act
            var response = await client.PostAsJsonAsync(
                $"/api/carts/{Guid.NewGuid()}/items", items);

            // Assert
            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        }
        [Fact]
        public async Task AddToCart_InvalidProducts_ReturnsArgumentException()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<BitCartDbContext>();

            db.Products.Add(new Product
            {
                Name = "Rice",
                Price = 100m,
                StockQuantity = 10
            });

            db.Products.Add(new Product
            {
                Name = "Sugar",
                Price = 50m,
                StockQuantity = 20
            });

            db.Carts.Add(new Cart
            {
                UpdatedAt = DateTime.UtcNow,
                Id = Guid.NewGuid(),
                GuestTokenHash = "GuestTokenHash"
            });           

            await db.SaveChangesAsync();

            var cart = db.Carts.First();

            var items = new List<AddCartItemRequest>
            {
                new(100, 2)
            };

            // Act
            var response = await client.PostAsJsonAsync(
                $"/api/carts/{cart.Id}/items", items);

            // Assert
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
        [Fact]
        public async Task AddToCart_ValidProductsValidCart_ReturnsOk()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<BitCartDbContext>();

            db.Products.Add(new Product
            {
                Name = "Rice",
                Price = 100m,
                StockQuantity = 10
            });

            db.Products.Add(new Product
            {
                Name = "Sugar",
                Price = 50m,
                StockQuantity = 20
            });

            db.Carts.Add(new Cart
            {
                UpdatedAt = DateTime.UtcNow,
                Id = Guid.NewGuid(),
                GuestTokenHash = "GuestTokenHash"
            });

            await db.SaveChangesAsync();

            var cart = db.Carts.First();
            var products = db.Products.ToList();           

            var items = products
                        .Select(p => new AddCartItemRequest(p.Id, 2))
                        .ToList();

            // Act
            var response = await client.PostAsJsonAsync(
                $"/api/carts/{cart.Id}/items", items);

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }
}
