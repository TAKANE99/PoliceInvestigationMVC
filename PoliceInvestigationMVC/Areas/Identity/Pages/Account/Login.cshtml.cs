using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PoliceInvestigationMVC.ApiServices;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace PoliceInvestigationMVC.Areas.Identity.Pages.Account;

public class LoginModel : PageModel
{
    private readonly ILogger<LoginModel> _logger;
    private readonly ApiCommunicationService _apiCommunicationService;

    public LoginModel(
        ILogger<LoginModel> logger,
        ApiCommunicationService apiCommunicationService)
    {
        _logger = logger;
        _apiCommunicationService = apiCommunicationService;
    }

    [BindProperty]
    public InputModel Input { get; set; } = default!;

    public string? ReturnUrl { get; set; }

    public IList<AuthenticationScheme> ExternalLogins { get; set; }
        = new List<AuthenticationScheme>();

    [TempData]
    public string? ErrorMessage { get; set; }

    public class InputModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Remember me?")]
        public bool RememberMe { get; set; }
    }

    public void OnGet(string? returnUrl = null)
    {
        if (!string.IsNullOrEmpty(ErrorMessage))
        {
            ModelState.AddModelError(string.Empty, ErrorMessage);
        }

        ReturnUrl = returnUrl ?? Url.Content("~/");
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        returnUrl ??= Url.Content("~/");
        ReturnUrl = returnUrl;

        if (!ModelState.IsValid)
        {
            return Page();
        }

        try
        {
            // Authenticate the user through the API.
            var apiLogin = await _apiCommunicationService.LoginAsync(
                Input.Email,
                Input.Password);

            if (apiLogin == null)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Unable to communicate with the authentication service. Please try again.");

                return Page();
            }

            if (string.IsNullOrWhiteSpace(apiLogin.Token))
            {
                ModelState.AddModelError(
                    string.Empty,
                    !string.IsNullOrWhiteSpace(apiLogin.ErrorMessage)
                        ? apiLogin.ErrorMessage
                        : !string.IsNullOrWhiteSpace(apiLogin.Message)
                            ? apiLogin.Message
                            : "Login failed. Please check your details.");

                return Page();
            }

            if (string.IsNullOrWhiteSpace(apiLogin.Email) ||
                (!apiLogin.MustChangePassword &&
                 (apiLogin.Roles == null || !apiLogin.Roles.Any())))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Invalid login response. Please contact the Administrator.");

                return Page();
            }

            // Build the MVC authenticated identity from the API response.
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, apiLogin.Email),
                new Claim(ClaimTypes.Email, apiLogin.Email)
            };

            // Only assign application roles after the temporary
            // password requirement has been satisfied.
            if (!apiLogin.MustChangePassword)
            {
                foreach (var role in apiLogin.Roles.Distinct())
                {
                    claims.Add(new Claim(ClaimTypes.Role, role));
                }
            }

            var identity = new ClaimsIdentity(
                claims,
                IdentityConstants.ApplicationScheme);

            var principal = new ClaimsPrincipal(identity);

            var authenticationProperties = new AuthenticationProperties
            {
                IsPersistent = Input.RememberMe,
                AllowRefresh = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddHours(1)
            };

            // Create the MVC authentication cookie.
            await HttpContext.SignInAsync(
                IdentityConstants.ApplicationScheme,
                principal,
                authenticationProperties);

            // Store the API JWT for subsequent API requests.
            HttpContext.Session.SetString("JWToken", apiLogin.Token);

            HttpContext.Session.SetString(
                "UserRoles",
                string.Join(",", apiLogin.Roles ?? new List<string>()));

            // Store whether the user must change their temporary password.
            HttpContext.Session.SetString(
                "MustChangePassword",
                apiLogin.MustChangePassword.ToString());

            await HttpContext.Session.CommitAsync();

            _logger.LogInformation(
                "User {Email} logged in through the API.",
                apiLogin.Email);

            // Force users with temporary passwords to the password-change page.
            if (apiLogin.MustChangePassword)
            {
                return LocalRedirect(
                    "/Identity/Account/ChangeTemporaryPassword");
            }

            if (!Url.IsLocalUrl(returnUrl))
            {
                returnUrl = Url.Content("~/");
            }

            return LocalRedirect(returnUrl);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "API login request failed.");

            ModelState.AddModelError(
                string.Empty,
                "The authentication service is currently unavailable. Please try again.");

            return Page();
        }
    }
}