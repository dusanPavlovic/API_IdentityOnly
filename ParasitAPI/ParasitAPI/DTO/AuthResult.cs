namespace ParasitAPI.DTO
{
    public class AuthResult
    {
        public bool Succeeded { get; set; }

        // Access token (JWT)
        public string Token { get; set; } = string.Empty;

        // Refresh token
        public string RefreshToken { get; set; } = string.Empty;

        // When the access token expires (UTC)
        public DateTime? TokenExpiresAt { get; set; }

        public List<string> Errors { get; set; } = new();
    }
}
