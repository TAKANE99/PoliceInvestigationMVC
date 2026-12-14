using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using PoliceInvestigationMVC.Data;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.ComponentModel.DataAnnotations;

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

        public AuthController(
            UserManager<ApplicationUser> userManager,
            IConfiguration configuration)
        {
            _userManager = userManager;
            _configuration = configuration;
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

            if (!roles.Any())
            {
                return Forbid();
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
}