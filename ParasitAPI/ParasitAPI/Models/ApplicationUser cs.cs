using Microsoft.AspNetCore.Identity;

namespace ParasitAPI.Models
{
    public class ApplicationUser : IdentityUser
    {
        // Profile fields from your requirement
        public string Name { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string InvoiceAddress { get; set; } = string.Empty;
        public string ImageUrl { get; set; } = string.Empty;
        public bool Company { get; set; } = false;
        public string VAT { get; set; } = string.Empty;
        public string SocialSecurityNumber { get; set; } = string.Empty;

        // Refresh tokens
        public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
    }
}
