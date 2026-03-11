using ParasitAPI.DTO;

namespace ParasitAPI.Services
{
    public interface IAuthService
    {
        Task<AuthResult> RegisterAsync(RegisterRequest request);
        Task<AuthResult> LoginAsync(LoginRequest request);
        Task<AuthResult> ForgotPasswordAsync(ForgotPasswordRequest request);
        Task<AuthResult> ResetPasswordAsync(ResetPasswordRequest request);

        Task<AuthResult> RefreshTokenAsync(RefreshTokenRequest request);
    }
}
