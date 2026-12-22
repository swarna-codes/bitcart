using BitCart.Api.Dtos;
using BitCart.Api.Services;
using System.Security.Claims;

namespace BitCart.Api.Endpoints
{
    public static class OrderEndpoints
    {
        public static void MapOrderEndpoints(this WebApplication app)
        {
            app.MapPost("/api/orders", PlaceOrderHandler)
               .RequireAuthorization();
        }

        private static async Task<IResult> PlaceOrderHandler(PlaceOrderRequest request,
            OrderService service,ClaimsPrincipal user)
        {
            string? userId = user.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Results.Unauthorized();
            }
            try
            {
                var order = await service.PlaceOrderAsync(request, userId);

                if (order == null)
                {
                    return Results.NotFound(new
                    {
                        Message = "Order could not be created."
                    });
                }
                return Results.Created($"/api/orders/{order.Id}", order);
            }
            catch (KeyNotFoundException ex)
            {
                return Results.NotFound(new { Message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return Results.BadRequest(new { Message = ex.Message });
            }
            catch (UnauthorizedAccessException)
            {
                return Results.Problem(
                    statusCode: 403,
                    title: "Access denied",
                    detail: "You are not authorized to access this cart."
                );
            }
        }
    }
}
