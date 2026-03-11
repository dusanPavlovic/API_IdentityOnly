namespace ParasitAPI.DTO
{
    public class RegisterRequest
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string InvoiceAddress { get; set; } = string.Empty;
        public string ImageUrl { get; set; } = string.Empty;
        public bool Company { get; set; } = false;
        public string VAT { get; set; } = string.Empty;
        public string SocialSecurityNumber { get; set; } = string.Empty;
    }
}
