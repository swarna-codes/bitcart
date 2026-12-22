using BitCart.Api.Data;
using BitCart.Api.Dtos;
using BitCart.Api.Models;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace BitCart.Tests
{
    public class OrderEndpointsTests
    {
        private static async Task AuthenticateAsync(HttpClient client)
        {
            var email = $"test-{Guid.NewGuid()}@bitcart.com";
            var password = "Test@12345";

            var registerResponse = await client.PostAsJsonAsync("/register", new
            {
                email,
                password
            });

            registerResponse.EnsureSuccessStatusCode();

            var loginResponse = await client.PostAsJsonAsync("/login", new
            {
                email,
                password
            });

            loginResponse.EnsureSuccessStatusCode();

            var login = await loginResponse.Content
                .ReadFromJsonAsync<LoginResponse>();

            Assert.NotNull(login);

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", login.AccessToken);
        }

        private record LoginResponse(string AccessToken);
        [Fact]
        public async Task PlaceOrder_WithoutAuthentication_Returns401()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            var request = new PlaceOrderRequest(Guid.NewGuid(), null);

            // Act
            var response = await client.PostAsJsonAsync("/api/orders", request);

            // Assert
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
        [Fact]
        public async Task PlaceOrder_CartNotFound_Returns404()
        {
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            await AuthenticateAsync(client);

            var request = new PlaceOrderRequest(
                Guid.NewGuid(),
                null);

            var response = await client.PostAsJsonAsync("/api/orders", request);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
        [Fact]
        public async Task PlaceOrder_EmptyCart_Returns400()
        {
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            await AuthenticateAsync(client);

            var createResponse = await client.PostAsync("/api/carts", null);
            createResponse.EnsureSuccessStatusCode();

            var cart = await createResponse.Content
                .ReadFromJsonAsync<CreateCartResponse>();

            Assert.NotNull(cart);

            var response = await client.PostAsJsonAsync(
                "/api/orders",
                new PlaceOrderRequest(cart.CartId, cart.GuestToken));

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
        [Fact]
        public async Task PlaceOrder_InvalidGuestToken_Returns403()
        {
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            await AuthenticateAsync(client);

            var createResponse = await client.PostAsync("/api/carts", null);
            createResponse.EnsureSuccessStatusCode();

            var cart = await createResponse.Content
                .ReadFromJsonAsync<CreateCartResponse>();

            Assert.NotNull(cart);

            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<BitCartDbContext>();

            var product = new Product
            {
                Name = "Rice",
                Price = 100m,
                StockQuantity = 10
            };

            db.Products.Add(product);
            await db.SaveChangesAsync();

            await client.PostAsJsonAsync(
                $"/api/carts/{cart.CartId}/items",
                new List<AddCartItemRequest>
                {
            new(product.Id, 1)
                });

            var response = await client.PostAsJsonAsync(
                "/api/orders",
                new PlaceOrderRequest(
                    cart.CartId,
                    "invalid-guest-token"));

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }
        [Fact]
        public async Task PlaceOrder_ValidCart_ReturnsCreated()
        {
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            await AuthenticateAsync(client);

            // Create a guest cart through the API
            var createResponse = await client.PostAsync("/api/carts", null);
            Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

            var createdCart = await createResponse.Content
                .ReadFromJsonAsync<CreateCartResponse>();

            Assert.NotNull(createdCart);

            // Add a product to the test database
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<BitCartDbContext>();

            var product = new Product
            {
                Name = "Rice",
                Price = 100m,
                StockQuantity = 10
            };

            db.Products.Add(product);
            await db.SaveChangesAsync();

            // Add product to cart
            var addResponse = await client.PostAsJsonAsync(
                $"/api/carts/{createdCart.CartId}/items",
                new List<AddCartItemRequest>
                {
            new(product.Id, 2)
                });

            Assert.Equal(HttpStatusCode.OK, addResponse.StatusCode);

            // Place order
            var response = await client.PostAsJsonAsync(
                "/api/orders",
                new PlaceOrderRequest(
                    createdCart.CartId,
                    createdCart.GuestToken));

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            var order = await response.Content.ReadFromJsonAsync<OrderResponse>();

            Assert.NotNull(order);
            Assert.Equal(200m, order.TotalAmount);
            Assert.Single(order.OrderItems);
        }
    }
}
