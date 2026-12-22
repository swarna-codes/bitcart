using BitCart.Api.Data;
using BitCart.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Net;
using System.Text;


namespace BitCart.Tests
{
    public class ProductEndpointTests
    {
        [Fact]
        public async Task GetProducts_WhenProductsExist_ReturnsAllProducts()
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

            await db.SaveChangesAsync();

            // Act
            var response = await client.GetAsync("/api/products");

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var products = await response.Content
                .ReadFromJsonAsync<List<Product>>();

            Assert.NotNull(products);
            Assert.Equal(2, products.Count);
        }
        [Fact]
        public async Task GetProducts_WhenProductsNotExist_ReturnsEmpty()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<BitCartDbContext>();           

            // Act
            var response = await client.GetAsync("/api/products");

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var products = await response.Content
                .ReadFromJsonAsync<List<Product>>();

            Assert.NotNull(products);
            Assert.Empty(products);
        }
        [Fact]
        public async Task GetProduct_WhenProductsExist_ReturnsCorrectProducts()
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

            await db.SaveChangesAsync();

            Product rice = db.Products.First(x => x.Name == "Rice");

            // Act
            var response = await client.GetAsync("/api/products/1");

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var product = await response.Content
                .ReadFromJsonAsync<Product>();

            Assert.NotNull(product);
            Assert.Equal(rice.Id, product.Id);
            Assert.Equal("Rice", product.Name);
            Assert.Equal(100m, product.Price);
            Assert.Equal(10, product.StockQuantity);
        }
        [Fact]
        public async Task GetProduct_WhenProductsDoesNotExist_ReturnsNotFound()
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

            await db.SaveChangesAsync();

            // Act
            var response = await client.GetAsync("/api/products/100");

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
    }
}
