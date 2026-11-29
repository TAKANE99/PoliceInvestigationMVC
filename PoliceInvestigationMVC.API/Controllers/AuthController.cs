using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using PoliceInvestigationMVC.Data;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace PoliceInvestigationMVC.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IConfiguration _configuration;

        // Inject Identity user management and JWT configuration.
        public AuthController(
            UserManager<ApplicationUser> userManager,
            IConfiguration configuration)
        {
            _userManager = userManager;
            _configuration = configuration;
        }

        // Allows an existing user to log in and receive a JWT token.
        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginDto dto)
        {
            // Reject invalid login input.
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            // Find the account using the submitted email.
            var user = await _userManager.FindByEmailAsync(dto.Email);

            // Return the same error for an unknown email or incorrect password.
            if (user == null ||
                !await _userManager.CheckPasswordAsync(user, dto.Password))
            {
                return Unauthorized(new
                {
                    message = "Invalid email or password."
                });
            }

            // Get the roles assigned to the authenticated user.
            var roles = await _userManager.GetRolesAsync(user);

            // Users without a role are not allowed to access the API.
            if (!roles.Any())
            {
                return Forbid();
            }

            // Add user identity and role information to the token.
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id),
                new Claim(ClaimTypes.Email, dto.Email)
            };

            // Include each role so the API can apply role-based access.
            foreach (var role in roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            // Create the signing key from the configured secret.
            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(
                    _configuration["Jwt:Key"]!));

            // Sign the token to prevent tampering.
            var credentials = new SigningCredentials(
                key, SecurityAlgorithms.HmacSha256);

            // Create a JWT that expires after one hour.
            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddHours(1),
                signingCredentials: credentials
            );

            // Convert the token into a string for the client.
            var tokenString =
                new JwtSecurityTokenHandler().WriteToken(token);

            // Return the token and user role information after login.
            return Ok(new
            {
                message = "Login successful.",
                email = dto.Email,
                roles = roles,
                token = tokenString
            });
        }
    }

    // Defines and validates the information required for login.
    public class LoginDto
    {
        [System.ComponentModel.DataAnnotations.Required]
        [System.ComponentModel.DataAnnotations.EmailAddress]
        public string Email { get; set; } = string.Empty;

        [System.ComponentModel.DataAnnotations.Required]
        public string Password { get; set; } = string.Empty;
    }
}