using BitCart.Api.Data;
using BitCart.Api.Dtos;
using BitCart.Api.Models;
using Microsoft.EntityFrameworkCore;


namespace BitCart.Api.Services
{
    public class OrderService(BitCartDbContext db, CartService cartService)
    {
        public async Task<OrderResponse?> PlaceOrderAsync(PlaceOrderRequest placeOrderReq, string userId)
        {
            Cart? cart = await db.Carts
                        .Include(c => c.Items)
                        .ThenInclude(i => i.Product)
                        .FirstOrDefaultAsync(c => c.Id == placeOrderReq.CartId);
            
            if (cart == null)
            {
                throw new KeyNotFoundException("Cart not found.");
            }
            if (!cart.Items.Any())
            {
                throw new InvalidOperationException("Cannot place an order with an empty cart.");
            }
            if (!cartService.ClaimCart(cart, userId, placeOrderReq.GuestToken))
            {
                throw new UnauthorizedAccessException(
                    "Invalid cart ownership.");
            }

            //Create new order obj and set deatisl from cart obj
            Order order = new Order();

            foreach (var cartItem in cart.Items)
            {
                OrderItem orderItem = new OrderItem()
                {
                     ProductId = cartItem.ProductId,
                     Quantity = cartItem.Quantity, 
                     UnitPrice = cartItem.Product.Price
                };
                order.Items.Add(orderItem);
            }

            decimal totalAmount = order.Items.Sum(i => i.UnitPrice * i.Quantity);
            order.CartId = cart.Id;
            order.TotalAmount = totalAmount;
            order.CreatedAt = DateTime.UtcNow;

            //save order to db
            db.Orders.Add(order);
            //db.SaveChanges();

            // 2. Create OrderResponse before clearing cart
            var orderItems = order.Items.Select(i => new OrderItemResponse(
                       i.ProductId,
                       cart.Items.First(c => c.ProductId == i.ProductId).Product.Name,
                       i.UnitPrice,
                       i.Quantity,
                       i.UnitPrice * i.Quantity
                       )).ToList();

            var response = new OrderResponse(
                    order.Id,
                    order.CreatedAt,
                    orderItems,
                    totalAmount
                );

            // 3. Clear cart
            cart.Items.Clear();
            await db.SaveChangesAsync();

            return response;
        }
    }
}
