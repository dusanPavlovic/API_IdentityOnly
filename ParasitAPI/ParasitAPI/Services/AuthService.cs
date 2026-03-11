using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using ParasitAPI.Data;
using ParasitAPI.DTO;
using ParasitAPI.Models;
using ParasitAPI.Services;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace ParasitAPI.Services
{
    public class AuthService : IAuthService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly JwtOptions _jwtOptions;
        private readonly IEmailSender _emailSender;
        private readonly IConfiguration _configuration;
        private readonly ApplicationDbContext _context;

        public AuthService(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IOptions<JwtOptions> jwtOptions,
            IEmailSender emailSender,
            IConfiguration configuration,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _jwtOptions = jwtOptions.Value;
            _emailSender = emailSender;
            _configuration = configuration;
            _context = context;
        }

        public async Task<AuthResult> RegisterAsync(RegisterRequest request)
        {
            var existingUser = await _userManager.FindByEmailAsync(request.Email);
            if (existingUser != null)
            {
                return new AuthResult
                {
                    Succeeded = false,
                    Errors = new List<string> { "User with this email already exists." }
                };
            }

            var user = new ApplicationUser
            {
                UserName = request.Email,   // internal username = email
                Email = request.Email,
                Name = request.Name,
                Address = request.Address,
                Phone = request.Phone,
                InvoiceAddress = request.InvoiceAddress,
                ImageUrl = request.ImageUrl,
                Company = request.Company,
                VAT = request.VAT,
                SocialSecurityNumber = request.SocialSecurityNumber
            };

            var createResult = await _userManager.CreateAsync(user, request.Password);

            if (!createResult.Succeeded)
            {
                return new AuthResult
                {
                    Succeeded = false,
                    Errors = createResult.Errors.Select(e => e.Description).ToList()
                };
            }

            // Default role = User
            await _userManager.AddToRoleAsync(user, "User");

            // Email confirmation token
            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);

            var appUrl = _configuration["AppUrl"] ?? "https://localhost:5001";
            var encodedUserId = Uri.EscapeDataString(user.Id);
            var encodedToken = Uri.EscapeDataString(token);

            var confirmUrl = $"{appUrl}/api/auth/confirm-email?userId={encodedUserId}&token={encodedToken}";

            var subject = "Confirm your email";
            var message = $@"
                <p>Hello {user.Name ?? user.Email},</p>
                <p>Thanks for registering. Please confirm your email by clicking the link below:</p>
                <p><a href=""{confirmUrl}"">Confirm Email</a></p>";

            if (!string.IsNullOrEmpty(user.Email))
            {
                await _emailSender.SendEmailAsync(user.Email, subject, message);
            }

            return new AuthResult
            {
                Succeeded = true,
                Token = string.Empty,
                RefreshToken = string.Empty,
                TokenExpiresAt = null,
                Errors = new List<string> { "Registration successful. Please confirm your email." }
            };
        }

        public async Task<AuthResult> LoginAsync(LoginRequest request)
        {
            var user = await _userManager.FindByEmailAsync(request.Email);
            if (user == null)
            {
                return new AuthResult
                {
                    Succeeded = false,
                    Errors = new List<string> { "Invalid email or password." }
                };
            }

            if (!user.EmailConfirmed)
            {
                return new AuthResult
                {
                    Succeeded = false,
                    Errors = new List<string> { "Email not confirmed. Please check your inbox." }
                };
            }

            var signInResult = await _signInManager.CheckPasswordSignInAsync(user, request.Password, false);

            if (!signInResult.Succeeded)
            {
                return new AuthResult
                {
                    Succeeded = false,
                    Errors = new List<string> { "Invalid email or password." }
                };
            }

            return await CreateAuthResultForUser(user);
        }

        public async Task<AuthResult> ForgotPasswordAsync(ForgotPasswordRequest request)
        {
            var user = await _userManager.FindByEmailAsync(request.Email);

            // Do not reveal if user exists
            if (user == null || !user.EmailConfirmed)
            {
                return new AuthResult
                {
                    Succeeded = true,
                    Errors = new List<string>
                    {
                        "If an account with that email exists, a reset link has been sent."
                    }
                };
            }

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);

            var appUrl = _configuration["AppUrl"] ?? "https://localhost:7292";
            var encodedEmail = Uri.EscapeDataString(user.Email);
            var encodedToken = Uri.EscapeDataString(token);

            var resetUrl = $"{appUrl}/reset-password?email={encodedEmail}&token={encodedToken}";

            var subject = "Reset your password";
            var message = $@"
                <p>Hello {user.Name ?? user.Email},</p>
                <p>We received a request to reset your password.</p>
                <p>You can reset it by clicking this link (if you have a web UI) or use the token below in the app:</p>
                <p><a href=""{resetUrl}"">Reset Password</a></p>
                <p>Token (for use in the app):</p>
                <p><code>{token}</code></p>";

            await _emailSender.SendEmailAsync(user.Email, subject, message);

            return new AuthResult
            {
                Succeeded = true,
                Errors = new List<string>
                {
                    "If an account with that email exists, a reset link has been sent."
                }
            };
        }

        public async Task<AuthResult> ResetPasswordAsync(ResetPasswordRequest request)
        {
            var user = await _userManager.FindByEmailAsync(request.Email);

            if (user == null)
            {
                return new AuthResult
                {
                    Succeeded = false,
                    Errors = new List<string> { "Invalid reset request." }
                };
            }

            var resetResult = await _userManager.ResetPasswordAsync(user, request.Token, request.NewPassword);

            if (!resetResult.Succeeded)
            {
                return new AuthResult
                {
                    Succeeded = false,
                    Errors = resetResult.Errors.Select(e => e.Description).ToList()
                };
            }

            return new AuthResult
            {
                Succeeded = true,
                Errors = new List<string> { "Password has been reset successfully." }
            };
        }

        public async Task<AuthResult> RefreshTokenAsync(RefreshTokenRequest request)
        {
            var existingToken = await _context.RefreshTokens
                .Include(rt => rt.User)
                .FirstOrDefaultAsync(rt => rt.Token == request.RefreshToken);

            if (existingToken == null || !existingToken.IsActive)
            {
                return new AuthResult
                {
                    Succeeded = false,
                    Errors = new List<string> { "Invalid or expired refresh token." }
                };
            }

            var user = existingToken.User;

            // revoke old token
            existingToken.RevokedAt = DateTime.UtcNow;

            // create new refresh token
            var newRefreshToken = CreateRefreshToken(user.Id);
            existingToken.ReplacedByToken = newRefreshToken.Token;

            _context.RefreshTokens.Add(newRefreshToken);

            await _context.SaveChangesAsync();

            // issue new access token
            var authClaims = await BuildClaimsForUser(user);
            var accessToken = GenerateJwtToken(authClaims, out var expiresAt);

            return new AuthResult
            {
                Succeeded = true,
                Token = accessToken,
                RefreshToken = newRefreshToken.Token,
                TokenExpiresAt = expiresAt
            };
        }

        // ----------------- helper methods -----------------

        private async Task<AuthResult> CreateAuthResultForUser(ApplicationUser user)
        {
            // clean up old inactive refresh tokens if you want
            // (optional housekeeping – can be skipped or simplified)

            var authClaims = await BuildClaimsForUser(user);
            var accessToken = GenerateJwtToken(authClaims, out var expiresAt);

            var refreshToken = CreateRefreshToken(user.Id);
            _context.RefreshTokens.Add(refreshToken);
            await _context.SaveChangesAsync();

            return new AuthResult
            {
                Succeeded = true,
                Token = accessToken,
                RefreshToken = refreshToken.Token,
                TokenExpiresAt = expiresAt
            };
        }

        private async Task<List<Claim>> BuildClaimsForUser(ApplicationUser user)
        {
            var authClaims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Email ?? string.Empty),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
                new Claim(ClaimTypes.NameIdentifier, user.Id),
                new Claim(ClaimTypes.Name, user.Name ?? user.Email ?? string.Empty)
            };

            var userRoles = await _userManager.GetRolesAsync(user);
            authClaims.AddRange(userRoles.Select(role => new Claim(ClaimTypes.Role, role)));

            return authClaims;
        }

        private string GenerateJwtToken(IEnumerable<Claim> claims, out DateTime expiresAt)
        {
            expiresAt = DateTime.UtcNow.AddMinutes(_jwtOptions.ExpireMinutes);

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtOptions.Key));
            var token = new JwtSecurityToken(
                issuer: _jwtOptions.Issuer,
                audience: _jwtOptions.Audience,
                expires: expiresAt,
                claims: claims,
                signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        private RefreshToken CreateRefreshToken(string userId)
        {
            var randomBytes = new byte[64];
            RandomNumberGenerator.Fill(randomBytes);
            var token = Convert.ToBase64String(randomBytes);

            return new RefreshToken
            {
                Token = token,
                UserId = userId,
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddDays(7) // refresh token lifetime
            };
        }
    }
}
