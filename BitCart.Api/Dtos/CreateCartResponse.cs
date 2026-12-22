namespace BitCart.Api.Dtos
{
    public record CreateCartResponse(
    Guid CartId,
    string GuestToken
    );
}
