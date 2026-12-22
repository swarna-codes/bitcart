namespace BitCart.Api.Dtos;

public record AddCartItemRequest(
    int ProductId, 
    int Quantity
 );
