using BitCart.Api.Endpoints;
using BitCart.Api.Data;
using Microsoft.EntityFrameworkCore;

public static class ProductEndpoints
{
    public static void MapProductEndpoints(this WebApplication app)
    {
        app.MapGet("/api/products", async (BitCartDbContext db) =>
            await db.Products.AsNoTracking().ToListAsync());

        app.MapGet("/api/products/{id:int}", async (int id, BitCartDbContext db) =>
            await db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id)
            is { } product
                ? Results.Ok(product)
                : Results.NotFound());
    }
}