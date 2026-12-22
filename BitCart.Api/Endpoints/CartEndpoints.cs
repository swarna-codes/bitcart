using BitCart.Api.Dtos;
using BitCart.Api.Services;

namespace BitCart.Api.Endpoints
{
    public static class CartEndpoints
    {
        public static void MapCartEndpoints(this WebApplication app)
        {  
            app.MapGet("/api/carts/{id:guid}", (Guid id, CartService service) =>
                service.Get(id) is { } cart
                    ? Results.Ok(cart)
                    : Results.NotFound()
            );

            app.MapPost("/api/carts", async  (CartService service) =>
            {
                var response = await service.CreateAsync();

                return Results.Created($"/api/carts/{response.CartId}", response);
            });

            app.MapPost("/api/carts/{cartId:guid}/items", async (Guid cartId, List<AddCartItemRequest> cartItems, CartService service) =>
            {
                try
                {
                    var cart = await service.AddToCart(cartId, cartItems);

                    return cart is null
                    ? Results.NotFound(new { Message = "Cart not found." })
                    : Results.Ok(cart);

                }
                catch (ArgumentException ex)
                {
                    return Results.BadRequest(new { Message = ex.Message });
                }
                catch (Exception ex)
                {
                    return Results.Problem(
                        statusCode: 500,
                        title: "Internal server error",
                        detail: ex.Message
                    );
                }
            });
        }
    }
}
