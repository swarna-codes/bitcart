using BitCart.Api.Data;
using BitCart.Api.Dtos;
using BitCart.Api.Models;
using BitCart.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using Xunit;

namespace BitCart.Tests.Services;

public class CartServiceAdditionalTests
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

    private static string HashToken(string token)
    {
        return Convert.ToHexString(
            SHA256.HashData(Convert.FromHexString(token))
        );
    }

    // TEST 1: Existing owner matches
    [Fact]
    public void ClaimCart_SameOwner_ReturnsTrue()
    {
        var (db, connection) = CreateDatabase();
        using (connection)
        using (db)
        {
            var service = new CartService(db);

            var cart = new Cart
            {
                UserId = "user1"
            };

            var result = service.ClaimCart(cart, "user1", null);

            Assert.True(result);
        }
    }

    // TEST 2: Different owner
    [Fact]
    public void ClaimCart_DifferentOwner_ReturnsFalse()
    {
        var (db, connection) = CreateDatabase();
        using (connection)
        using (db)
        {
            var service = new CartService(db);

            var cart = new Cart
            {
                UserId = "user1"
            };

            var result = service.ClaimCart(cart, "user2", null);

            Assert.False(result);
        }
    }

    // TEST 3: Missing guest token
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ClaimCart_MissingToken_ReturnsFalse(string? token)
    {
        var (db, connection) = CreateDatabase();
        using (connection)
        using (db)
        {
            var service = new CartService(db);
            var cart = new Cart();

            Assert.False(service.ClaimCart(cart, "user1", token));
        }
    }

    // TEST 4: Incorrect token length
    [Fact]
    public void ClaimCart_InvalidTokenLength_ReturnsFalse()
    {
        var (db, connection) = CreateDatabase();
        using (connection)
        using (db)
        {
            var service = new CartService(db);
            var cart = new Cart();

            Assert.False(
                service.ClaimCart(cart, "user1", "ABC123")
            );
        }
    }

    // TEST 5: Invalid hexadecimal token
    [Fact]
    public void ClaimCart_InvalidHexToken_ReturnsFalse()
    {
        var (db, connection) = CreateDatabase();
        using (connection)
        using (db)
        {
            var service = new CartService(db);
            var cart = new Cart();

            var invalidToken = new string('Z', 64);

            Assert.False(
                service.ClaimCart(cart, "user1", invalidToken)
            );
        }
    }

    // TEST 6: Missing stored token hash
    [Fact]
    public void ClaimCart_MissingStoredHash_ReturnsFalse()
    {
        var (db, connection) = CreateDatabase();
        using (connection)
        using (db)
        {
            var service = new CartService(db);

            var cart = new Cart
            {
                GuestTokenHash = null
            };

            var token = Convert.ToHexString(
                RandomNumberGenerator.GetBytes(32)
            );

            Assert.False(
                service.ClaimCart(cart, "user1", token)
            );
        }
    }

    // TEST 7: Incorrect guest token
    [Fact]
    public void ClaimCart_WrongGuestToken_ReturnsFalse()
    {
        var (db, connection) = CreateDatabase();
        using (connection)
        using (db)
        {
            var service = new CartService(db);

            var correctToken = Convert.ToHexString(
                RandomNumberGenerator.GetBytes(32)
            );

            var wrongToken = Convert.ToHexString(
                RandomNumberGenerator.GetBytes(32)
            );

            var cart = new Cart
            {
                GuestTokenHash = HashToken(correctToken)
            };

            Assert.False(
                service.ClaimCart(cart, "user1", wrongToken)
            );

            Assert.Null(cart.UserId);
        }
    }

    // TEST 8: Valid guest token
    [Fact]
    public void ClaimCart_ValidGuestToken_ClaimsCart()
    {
        var (db, connection) = CreateDatabase();
        using (connection)
        using (db)
        {
            var service = new CartService(db);

            var token = Convert.ToHexString(
                RandomNumberGenerator.GetBytes(32)
            );

            var cart = new Cart
            {
                GuestTokenHash = HashToken(token)
            };

            var result = service.ClaimCart(cart, "user1", token);

            Assert.True(result);
            Assert.Equal("user1", cart.UserId);
            Assert.Null(cart.GuestTokenHash);
        }
    }

    // TEST 9: Get nonexistent cart
    [Fact]
    public void Get_NonexistentCart_ReturnsNull()
    {
        var (db, connection) = CreateDatabase();
        using (connection)
        using (db)
        {
            var service = new CartService(db);

            var result = service.Get(Guid.NewGuid());

            Assert.Null(result);
        }
    }

    // TEST 10: Get existing cart
    [Fact]
    public void Get_ExistingCart_ReturnsCart()
    {
        var (db, connection) = CreateDatabase();
        using (connection)
        using (db)
        {
            var cart = new Cart();

            db.Carts.Add(cart);
            db.SaveChanges();

            var service = new CartService(db);

            var result = service.Get(cart.Id);

            Assert.NotNull(result);
            Assert.Equal(cart.Id, result.Id);
        }
    }

    // TEST 11: AddToCart with nonexistent cart
    [Fact]
    public async Task AddToCart_NonexistentCart_ReturnsNull()
    {
        var (db, connection) = CreateDatabase();
        using (connection)
        using (db)
        {
            var service = new CartService(db);

            var result = await service.AddToCart(
                Guid.NewGuid(),
                new List<AddCartItemRequest>()
            );

            Assert.Null(result);
        }
    }
}