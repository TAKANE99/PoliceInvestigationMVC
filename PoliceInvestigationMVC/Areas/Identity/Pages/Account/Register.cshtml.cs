using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace PoliceInvestigationMVC.Areas.Identity.Pages.Account;

public class RegisterModel : PageModel
{
    public string? ReturnUrl { get; set; }

    public void OnGet(string? returnUrl = null)
    {
        ReturnUrl = returnUrl;
    }

    // Public self-registration is disabled.
    // Police Officer accounts are created by Administrators
    // through the Police Officers management module.
    public IActionResult OnPost()
    {
        return Forbid();
    }
}