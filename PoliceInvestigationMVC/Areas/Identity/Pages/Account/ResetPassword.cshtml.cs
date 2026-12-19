using System.ComponentModel.DataAnnotations;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace PoliceInvestigationMVC.Areas.Identity.Pages.Account;

public class ResetPasswordModel : PageModel
{
    private readonly IHttpClientFactory _httpClientFactory;

    public ResetPasswordModel(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public class InputModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [StringLength(100, MinimumLength = 8,
            ErrorMessage = "The password must be at least 8 characters long.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Display(Name = "Confirm password")]
        [Compare("Password",
            ErrorMessage = "The password and confirmation password do not match.")]
        public string? ConfirmPassword { get; set; }

        [Required]
        public string Code { get; set; } = string.Empty;
    }

    public IActionResult OnGet(string? email = null, string? token = null)
    {
        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(token))
        {
            return BadRequest("A valid email and reset token must be supplied.");
        }

        Input = new InputModel
        {
            Email = email,
            Code = token
        };

        return Page();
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
                "api/Auth/reset-password",
                new
                {
                    Email = Input.Email,
                    Token = Input.Code,
                    NewPassword = Input.Password
                });

            if (response.IsSuccessStatusCode)
            {
                return RedirectToPage("./ResetPasswordConfirmation");
            }

            var apiError = await response.Content.ReadFromJsonAsync<ApiError>();

            ModelState.AddModelError(
                string.Empty,
                apiError?.Message ?? "Password reset failed. Please check your reset link and try again.");

            return Page();
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError(
                string.Empty,
                "Unable to connect to the API. Please try again later.");

            return Page();
        }
    }

    private class ApiError
    {
        public string? Message { get; set; }
    }
}