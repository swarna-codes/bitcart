namespace BitCart.Api.Dtos
{
    public record OrderResponse(
        Guid Id,
        DateTime CreatedAt,
        List<OrderItemResponse> OrderItems,
        decimal TotalAmount
    );
    public record OrderItemResponse(
        int ProductId,
        string ProductName,
        decimal UnitPrice, 
        int Quantity,
        decimal SubTotal 
    );    
}
