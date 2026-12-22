namespace BitCart.Api.Dtos
{
    public record CartResponse(
        Guid Id,
        DateTime UpdatedAt,
        List<CartItemResponse> Items,
        decimal TotalAmount,
        List<CartErrorResponse> Errors
    );
    public record CartItemResponse(
        int ProductId,
        string ProductName,
        decimal UnitPrice,
        int Quantity,
        decimal SubTotal
    );
    public record CartErrorResponse(
        int ProductId,
        string Message
    );
}
