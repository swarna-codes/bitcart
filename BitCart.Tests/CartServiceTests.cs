using BitCart.Api.Dtos;
using BitCart.Api.Models;
using BitCart.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
namespace BitCart.Tests
{
    public class CartServiceTests
    {
        [Fact]
        public async Task CreateAsync_ShouldSaveCartToDatabase()
        {
            // Arrange
            using var connection = new SqliteConnection("DataSource=:memory:");
            connection.Open();

            using var db = TestDbContextFactory.Create(connection);
            var service = new CartService(db);

            // Act
            var response = await service.CreateAsync();

            // Assert
            var savedCart = await db.Carts.FindAsync(response.CartId);

            Assert.NotNull(savedCart);
            Assert.NotNull(savedCart.GuestTokenHash);
            Assert.NotEqual(response.GuestToken, savedCart.GuestTokenHash);
        }
        [Fact]
        public async Task AddToCart_ValidProduct_AddsItemAndCalculatesTotal()
        {
            // Arrange
            using var connection = new SqliteConnection("DataSource=:memory:");
            connection.Open();

            using var db = TestDbContextFactory.Create(connection);
            var service = new CartService(db);

            var product = new Product
            {
                Name = "Rice",
                Price = 100m,
                StockQuantity = 10
            };

            var cart = new Cart();

            db.Products.Add(product);
            db.Carts.Add(cart);
            db.SaveChanges();

            var items = new List<AddCartItemRequest>
    {
        new(product.Id, 2)
    };

            // Act
            var response = await service.AddToCart(cart.Id, items);

            // Assert
            Assert.NotNull(response);
            Assert.Single(response.Items);
            Assert.Equal(2, response.Items[0].Quantity);
            Assert.Equal(200m, response.TotalAmount);
        }
        [Fact]
        public async Task AddToCart_InvalidProduct_ReturnsError()
        {
            // Arrange
            using var connection = new SqliteConnection("DataSource=:memory:");
            connection.Open();

            using var db = TestDbContextFactory.Create(connection);
            var service = new CartService(db);

            var cart = new Cart();
            db.Carts.Add(cart);
            db.SaveChanges();

            var items = new List<AddCartItemRequest>
            {
                new(999, 2)
            };

            // Act & Assert
            var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
                service.AddToCart(cart.Id, items));

            Assert.Equal("No valid products found.", exception.Message);
        }
        [Fact]
        public async Task AddToCart_CartNotFound_ReturnsNull()
        {
            // Arrange
            using var connection = new SqliteConnection("DataSource=:memory:");
            connection.Open();

            using var db = TestDbContextFactory.Create(connection);
            var service = new CartService(db);

            var invalidCartId = Guid.NewGuid();

            var items = new List<AddCartItemRequest>
    {
        new(1, 2)
    };

            // Act
            var response = await service.AddToCart(invalidCartId, items);

            // Assert
            Assert.Null(response);
        }
        [Fact]
        public async Task AddToCart_ExistingProduct_UpdatesQuantity()
        {
            // Arrange
            using var connection = new SqliteConnection("DataSource=:memory:");
            connection.Open();

            using var db = TestDbContextFactory.Create(connection);
            var service = new CartService(db);

            var product = new Product
            {
                Name = "Rice",
                Price = 100m,
                StockQuantity = 10
            };

            var cart = new Cart();
            db.Products.Add(product);
            db.Carts.Add(cart);
            db.SaveChanges();

            // Add product initially
            await service.AddToCart(cart.Id,
                new List<AddCartItemRequest> { new(product.Id, 2) });

            // Act: Update quantity to 5
            var response = await service.AddToCart(cart.Id,
                new List<AddCartItemRequest> { new(product.Id, 5) });

            // Assert
            Assert.NotNull(response);
            Assert.Single(response.Items);
            Assert.Equal(7, response.Items[0].Quantity);
            Assert.Equal(700m, response.TotalAmount);
        }
        [Fact]
        public async Task ClaimCart_ValidGuestToken_AssignsUser()
        {
            // Arrange
            using var connection = new SqliteConnection("DataSource=:memory:");
            connection.Open();

            using var db = TestDbContextFactory.Create(connection);
            var service = new CartService(db);

            var response = await service.CreateAsync();

            var cart = await db.Carts.FindAsync(response.CartId);

            Assert.NotNull(cart);

            string userId = "test-user-123";

            // Act
            bool result = service.ClaimCart(
                cart,
                userId,
                response.GuestToken
            );

            // Assert
            Assert.True(result);
            Assert.Equal(userId, cart.UserId);
            Assert.Null(cart.GuestTokenHash);
        }
        [Fact]
        public async Task ClaimCart_InvalidGuestToken_ReturnsFalse()
        {
            // Arrange
            using var connection = new SqliteConnection("DataSource=:memory:");
            connection.Open();

            using var db = TestDbContextFactory.Create(connection);
            var service = new CartService(db);

            var response = await service.CreateAsync();
            var cart = await db.Carts.FindAsync(response.CartId);

            Assert.NotNull(cart);

            string originalHash = cart.GuestTokenHash!;

            // Generate a different valid token
            string invalidToken = Convert.ToHexString(
                RandomNumberGenerator.GetBytes(32));

            // Act
            bool result = service.ClaimCart(
                cart,
                "test-user-123",
                invalidToken
            );

            // Assert
            Assert.False(result);
            Assert.Null(cart.UserId);
            Assert.Equal(originalHash, cart.GuestTokenHash);
        }
        [Fact]
        public async Task ClaimCart_MissingGuestToken_ReturnsFalse()
        {
            using var connection = new SqliteConnection("DataSource=:memory:");
            connection.Open();

            using var db = TestDbContextFactory.Create(connection);
            var service = new CartService(db);

            var response = await service.CreateAsync();
            var cart = await db.Carts.FindAsync(response.CartId);

            Assert.NotNull(cart);

            // Act
            bool result = service.ClaimCart(cart, "user-123", null);

            // Assert
            Assert.False(result);
            Assert.Null(cart.UserId);
            Assert.NotNull(cart.GuestTokenHash);
        }
        [Fact]
        public async Task ClaimCart_SameUser_ReturnsTrue()
        {
            using var connection = new SqliteConnection("DataSource=:memory:");
            connection.Open();

            using var db = TestDbContextFactory.Create(connection);
            var service = new CartService(db);

            var response = await service.CreateAsync();
            var cart = await db.Carts.FindAsync(response.CartId);

            Assert.NotNull(cart);

            cart.UserId = "user-123";

            // Act
            bool result = service.ClaimCart(cart, "user-123", null);

            // Assert
            Assert.True(result);
            Assert.Equal("user-123", cart.UserId);
        }
        [Fact]
        public async Task ClaimCart_DifferentUser_ReturnsFalse()
        {
            using var connection = new SqliteConnection("DataSource=:memory:");
            connection.Open();

            using var db = TestDbContextFactory.Create(connection);
            var service = new CartService(db);

            var response = await service.CreateAsync();
            var cart = await db.Carts.FindAsync(response.CartId);

            Assert.NotNull(cart);

            cart.UserId = "user-123";

            // Act
            bool result = service.ClaimCart(cart, "user-456", null);

            // Assert
            Assert.False(result);
            Assert.Equal("user-123", cart.UserId);
        }
    }
}
