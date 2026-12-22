namespace BitCart.Api.Dtos
{
    public record PlaceOrderRequest(
        Guid CartId,
        string? GuestToken
    );
}
