using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;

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

        // Remove the API JWT and stored user roles.
        HttpContext.Session.Remove("JWToken");
        HttpContext.Session.Remove("UserRoles");

        // Complete the session changes.
        await HttpContext.Session.CommitAsync();

        _logger.LogInformation("User logged out.");

        if (!string.IsNullOrEmpty(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToPage("/Index");
    }
}