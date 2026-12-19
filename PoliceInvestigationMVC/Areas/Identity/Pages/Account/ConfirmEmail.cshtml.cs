using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace PoliceInvestigationMVC.Areas.Identity.Pages.Account;

public class ConfirmEmailModel : PageModel
{
    [TempData]
    public string? StatusMessage { get; set; }

    public IActionResult OnGet()
    {
        StatusMessage = "Email confirmation is not required. Please log in.";
        return RedirectToPage("/Account/Login");
    }
}