using System.ComponentModel.DataAnnotations;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PoliceInvestigationMVC.ApiServices;

namespace PoliceInvestigationMVC.Areas.Identity.Pages.Account;

public class ChangeTemporaryPasswordModel : PageModel
{
    private readonly ApiCommunicationService _apiService;
    private readonly ILogger<ChangeTemporaryPasswordModel> _logger;

    public ChangeTemporaryPasswordModel(
        ApiCommunicationService apiService,
        ILogger<ChangeTemporaryPasswordModel> logger)
    {
        _apiService = apiService;
        _logger = logger;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? ErrorMessage { get; set; }

    public class InputModel
    {
        [Required]
        [DataType(DataType.Password)]
        [Display(Name = "Current temporary password")]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required]
        [StringLength(100, MinimumLength = 8)]
        [DataType(DataType.Password)]
        [Display(Name = "New password")]
        public string NewPassword { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        [Display(Name = "Confirm new password")]
        [Compare(nameof(NewPassword), ErrorMessage = "The new passwords do not match.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public IActionResult OnGet()
    {
        if (HttpContext.Session.GetString("MustChangePassword") != "True")
        {
            return RedirectToPage("/Index");
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (HttpContext.Session.GetString("MustChangePassword") != "True")
        {
            return RedirectToPage("/Index");
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        try
        {
            using var response = await _apiService.ChangeTemporaryPasswordAsync(
                Input.CurrentPassword,
                Input.NewPassword);

            if (response.IsSuccessStatusCode)
            {
                await HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
                HttpContext.Session.Clear();

                TempData["StatusMessage"] =
                    "Your password has been changed successfully. Please log in using your new password.";

                return RedirectToPage("/Account/Login");
            }

            var responseContent = await response.Content.ReadAsStringAsync();

            ErrorMessage = ExtractErrorMessage(responseContent);

            if (string.IsNullOrWhiteSpace(ErrorMessage))
            {
                ErrorMessage = "The password could not be changed. Please check your details and try again.";
            }

            return Page();
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "API error while changing temporary password.");

            ErrorMessage = "Unable to contact the server. Please try again later.";
            return Page();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error while changing temporary password.");

            ErrorMessage = "An unexpected error occurred. Please try again.";
            return Page();
        }
    }

    private static string ExtractErrorMessage(string responseContent)
    {
        try
        {
            using var document = JsonDocument.Parse(responseContent);

            if (document.RootElement.TryGetProperty("message", out var message))
            {
                return message.GetString() ?? string.Empty;
            }

            if (document.RootElement.TryGetProperty("errors", out var errors))
            {
                return errors.ToString();
            }
        }
        catch (JsonException)
        {
            // The response was not valid JSON.
        }

        return string.Empty;
    }
}
