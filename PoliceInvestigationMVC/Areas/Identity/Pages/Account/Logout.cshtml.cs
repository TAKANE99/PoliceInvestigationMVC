using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace PoliceInvestigationMVC.Areas.Identity.Pages.Account;

public class LogoutModel : PageModel
{
    private readonly ILogger<LogoutModel> _logger;

    public LogoutModel(ILogger<LogoutModel> logger)
    {
        _logger = logger;
    }

    public async Task<IActionResult> OnPost(string? returnUrl = null)
    {
        // Sign out of the MVC application authentication cookie.
        await HttpContext.SignOutAsync(
            IdentityConstants.ApplicationScheme);

        // Remove all authentication-related session information.
        HttpContext.Session.Remove("JWToken");
        HttpContext.Session.Remove("UserRoles");
        HttpContext.Session.Remove("MustChangePassword");

        // Complete the session changes.
        await HttpContext.Session.CommitAsync();

        _logger.LogInformation("User logged out.");

        if (!string.IsNullOrEmpty(returnUrl) &&
            Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToPage("/Index");
    }
}