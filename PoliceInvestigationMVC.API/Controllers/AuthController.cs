using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using PoliceInvestigationMVC.Data;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace PoliceInvestigationMVC.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private const string MustChangePasswordClaim =
            "MustChangePassword";

        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IConfiguration _configuration;

        private readonly ApplicationDbContext _context;

        public AuthController(
            UserManager<ApplicationUser> userManager,
            IConfiguration configuration,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _configuration = configuration;
            _context = context;
        }

        // POST: api/Auth/login
        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var user = await _userManager.FindByEmailAsync(dto.Email);

            if (user == null ||
                !await _userManager.CheckPasswordAsync(user, dto.Password))
            {
                return Unauthorized(new
                {
                    message = "Invalid email or password."
                });
            }

            var roles = await _userManager.GetRolesAsync(user);

            // Check employment status for Police Officers.
            if (roles.Contains("PoliceOfficer"))
            {
                var policeOfficer = await _context.PoliceOfficers
                    .FirstOrDefaultAsync(o => o.ApplicationUserId == user.Id);

                if (policeOfficer == null)
                {
                    return Unauthorized(new
                    {
                        message = "Police Officer record not found. Please contact the Administrator."
                    });
                }

                if (!string.Equals(
                    policeOfficer.EmploymentStatus?.Trim(),
                    "Active",
                    StringComparison.OrdinalIgnoreCase))
                {
                    return Unauthorized(new
                    {
                        message = "Your account is inactive because your employment status is " +
                                  policeOfficer.EmploymentStatus +
                                  ". Please contact your Station Administrator."
                    });
                }
            }

            var userClaims = await _userManager.GetClaimsAsync(user);

            bool mustChangePassword = userClaims.Any(c =>
                c.Type == MustChangePasswordClaim &&
                c.Value == "true");

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id),
                new Claim(ClaimTypes.Name, user.Email ?? dto.Email),
                new Claim(ClaimTypes.Email, user.Email ?? dto.Email)
            };

            if (mustChangePassword)
            {
                // Temporary login token: no Administrator or
                // PoliceOfficer role claims are included.
                claims.Add(new Claim(
                    MustChangePasswordClaim, "true"));
            }
            else
            {
                // Normal access is granted only after the
                // temporary password has been changed.
                foreach (var role in roles)
                {
                    claims.Add(new Claim(ClaimTypes.Role, role));
                }
            }

            var jwtKey = _configuration["Jwt:Key"]
                ?? throw new InvalidOperationException(
                    "JWT signing key is missing.");

            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtKey));

            var credentials = new SigningCredentials(
                key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddHours(1),
                signingCredentials: credentials);

            var tokenString =
                new JwtSecurityTokenHandler().WriteToken(token);

            return Ok(new
            {
                message = "Login successful.",
                email = user.Email,
                roles = mustChangePassword
                ? new List<string>()
                : roles,
                mustChangePassword = mustChangePassword,
                token = tokenString
            });
        }

        // POST: api/Auth/change-temporary-password
        [Authorize]
        [HttpPost("change-temporary-password")]
        public async Task<IActionResult> ChangeTemporaryPassword(
            ChangeTemporaryPasswordDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized(new
                {
                    message = "Unable to identify the logged-in user."
                });
            }

            var user = await _userManager.FindByIdAsync(userId);

            if (user == null)
            {
                return NotFound(new
                {
                    message = "User account not found."
                });
            }

            var userClaims = await _userManager.GetClaimsAsync(user);

            bool mustChangePassword = userClaims.Any(c =>
                c.Type == MustChangePasswordClaim &&
                c.Value == "true");

            if (!mustChangePassword)
            {
                return BadRequest(new
                {
                    message = "This account does not require a temporary password change."
                });
            }

            var result = await _userManager.ChangePasswordAsync(
                user,
                dto.CurrentPassword,
                dto.NewPassword);

            if (!result.Succeeded)
            {
                return BadRequest(new
                {
                    message = "Unable to change the password.",
                    errors = result.Errors.Select(e => e.Description)
                });
            }

            var temporaryPasswordClaim = userClaims.First(c =>
                c.Type == MustChangePasswordClaim &&
                c.Value == "true");

            var removeClaimResult = await _userManager.RemoveClaimAsync(
                user,
                temporaryPasswordClaim);

            if (!removeClaimResult.Succeeded)
            {
                return StatusCode(500, new
                {
                    message = "The password was changed, but the temporary access restriction could not be removed. Please contact the Administrator."
                });
            }

            return Ok(new
            {
                message = "Password changed successfully. Please log in again using your new password."
            });
        }

        // POST: api/Auth/forgot-password
        [AllowAnonymous]
        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var user = await _userManager.FindByEmailAsync(dto.Email);

            // Return the same response whether the account exists or not.
            // This prevents revealing registered email addresses.
            if (user == null)
            {
                return Ok(new
                {
                    message = "If the account exists, password-reset instructions will be generated."
                });
            }

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);

            var clientBaseUrl = _configuration["Client:BaseUrl"];

            if (string.IsNullOrWhiteSpace(clientBaseUrl))
            {
                Console.WriteLine("PASSWORD RESET TOKEN (DEVELOPMENT ONLY)");
                Console.WriteLine($"Email: {user.Email}");
                Console.WriteLine($"Token: {token}");
            }
            else
            {
                var resetLink =
                    $"{clientBaseUrl.TrimEnd('/')}/Identity/Account/ResetPassword" +
                    $"?email={Uri.EscapeDataString(user.Email!)}" +
                    $"&token={Uri.EscapeDataString(token)}";

                // Development-only dummy email. No email is sent.
                Console.WriteLine("========== PASSWORD RESET LINK ==========");
                Console.WriteLine(resetLink);
                Console.WriteLine("==========================================");
            }

            return Ok(new
            {
                message = "If the account exists, password-reset instructions will be generated."
            });
        }


        // POST: api/Auth/reset-password
        [AllowAnonymous]
        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword(ResetPasswordDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var user = await _userManager.FindByEmailAsync(dto.Email);

            if (user == null)
            {
                return BadRequest(new
                {
                    message = "Invalid password-reset request."
                });
            }

            var result = await _userManager.ResetPasswordAsync(
                user,
                dto.Token,
                dto.NewPassword);

            if (!result.Succeeded)
            {
                return BadRequest(new
                {
                    message = "Password reset failed.",
                    errors = result.Errors.Select(e => e.Description)
                });
            }

            return Ok(new
            {
                message = "Your password has been reset successfully. You can now log in."
            });
        }
        
    }

    public class LoginDto
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;
    }

    public class ChangeTemporaryPasswordDto
    {
        [Required]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required]
        [StringLength(100, MinimumLength = 8)]
        public string NewPassword { get; set; } = string.Empty;
    }

    public class ForgotPasswordDto
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;
    }

    public class ResetPasswordDto
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string Token { get; set; } = string.Empty;

        [Required]
        [StringLength(100, MinimumLength = 8)]
        public string NewPassword { get; set; } = string.Empty;
    }
}