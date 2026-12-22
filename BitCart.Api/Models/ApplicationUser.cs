using Microsoft.AspNetCore.Identity;

namespace BitCart.Api.Models
{
    public class ApplicationUser : IdentityUser
    {
        public ICollection<Cart> Carts { get; set; } = new List<Cart>();

    }
}
