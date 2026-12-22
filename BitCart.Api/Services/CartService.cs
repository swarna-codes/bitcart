using BitCart.Api.Data;
using BitCart.Api.Dtos;
using BitCart.Api.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace BitCart.Api.Services
{
    public class CartService(BitCartDbContext db)
    {
        public async Task<CreateCartResponse> CreateAsync()
        {
            var guestToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

            var tokenHash = Convert.ToHexString(SHA256.HashData(Convert.FromHexString(guestToken)));

            Cart cart = new Cart
            {
                GuestTokenHash = tokenHash
            };
            db.Carts.Add(cart);

            await db.SaveChangesAsync();

            return new CreateCartResponse(
                    cart.Id,
                    guestToken
            );
        }
       
        public Cart? Get(Guid id) =>
        db.Carts
            .AsNoTracking()
            //.Include(c => c.Items)
            //.ThenInclude(i => i.Product)
            .FirstOrDefault(c => c.Id == id);

        public async Task<CartResponse?> AddToCart(Guid cartId, List<AddCartItemRequest> items)
        {
            //Thread.Sleep(9000);
            Cart? cart = await db.Carts
                        .Include(c => c.Items)
                        .ThenInclude(i => i.Product)
                        .FirstOrDefaultAsync(c => c.Id == cartId);

            if (cart == null)
            {
                return null;
            }

            List<CartErrorResponse> errors = new();
            List<AddCartItemRequest> validItems = items.Where(x => x.Quantity > 0).ToList();

            var productIds = validItems.Select(x => x.ProductId).Distinct().ToList();

            // Runs ONE query for all products instead of N queries inside the loop
            var validProducts = await db.Products
                                .Where(p => productIds.Contains(p.Id))
                                .ToDictionaryAsync(p => p.Id);

            if (validProducts == null || validProducts.Count <= 0)
            {
                throw new ArgumentException("No valid products found.");
            }

            foreach (var v in validItems)
            {
                // Checks in-memory dictionary instead of hitting the database
                if (!validProducts.TryGetValue(v.ProductId, out var product))
                {
                    errors.Add(new CartErrorResponse(v.ProductId, "Product ID does not exist."));
                    continue;
                }
                var existingItem = cart.Items.FirstOrDefault(i => i.ProductId == v.ProductId);

                if (existingItem != null)
                {
                    existingItem.Quantity = existingItem.Quantity + v.Quantity;
                }
                else
                {
                    CartItem cartItem = new()
                    {
                        CartId = cartId,
                        ProductId = v.ProductId,
                        Quantity = v.Quantity,                        
                    };
                    cart.Items.Add(cartItem);
                }
            }
            cart.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();

            var cartItems = cart.Items.Select(i => new CartItemResponse(
                            i.ProductId,
                            i.Product.Name,
                            i.Product.Price,
                            i.Quantity,
                            i.Product.Price * i.Quantity
                            )).ToList();

            decimal totalAmount = cartItems.Sum(i => i.SubTotal);

            // Map Entity -> Response DTO (breaks the circular reference)
            return new CartResponse(
                cart.Id,
                cart.UpdatedAt,
                cart.Items.Select(i => new CartItemResponse(i.ProductId, i.Product.Name, i.Product.Price, i.Quantity, i.Product.Price * i.Quantity)).ToList(),
                totalAmount,
                errors
            );
        }
        public bool ClaimCart(Cart cart, string userId, string? guestToken)
        {
            // Already owned by a user
            if (cart.UserId != null)
                return cart.UserId == userId;

            // Guest token is required
            if (string.IsNullOrWhiteSpace(guestToken))
                return false;

            // Validate token format
            if (guestToken.Length != 64)
                return false;

            byte[] tokenBytes;

            try
            {
                tokenBytes = Convert.FromHexString(guestToken);
            }
            catch (FormatException)
            {
                return false;
            }

            var hashBytes = SHA256.HashData(tokenBytes);

            if (string.IsNullOrEmpty(cart.GuestTokenHash))
                return false;

            var storedHash = Convert.FromHexString(cart.GuestTokenHash);

            if (!CryptographicOperations.FixedTimeEquals(hashBytes, storedHash))
                return false;

            // Claim the cart
            cart.UserId = userId;
            cart.GuestTokenHash = null;
            storedHash = null;

            return true;
        }        
    }
}
