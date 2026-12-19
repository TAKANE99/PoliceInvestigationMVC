using System.ComponentModel.DataAnnotations;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace PoliceInvestigationMVC.Areas.Identity.Pages.Account;

public class ForgotPasswordModel : PageModel
{
    private readonly IHttpClientFactory _httpClientFactory;

    public ForgotPasswordModel(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? ErrorMessage { get; set; }

    public class InputModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
            return Page();

        try
        {
            var client = _httpClientFactory.CreateClient(
                "PoliceInvestigationAPI");

            var response = await client.PostAsJsonAsync(
                "api/Auth/forgot-password",
                new { Email = Input.Email });

            if (response.IsSuccessStatusCode)
            {
                return RedirectToPage("./ForgotPasswordConfirmation");
            }

            ErrorMessage = "Unable to process your request. Please try again.";
            return Page();
        }
        catch (HttpRequestException)
        {
            ErrorMessage = "Unable to connect to the API. Please try again later.";
            return Page();
        }
    }
}