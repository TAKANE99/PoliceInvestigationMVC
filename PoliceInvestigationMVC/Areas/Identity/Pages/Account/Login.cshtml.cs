// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;
using PoliceInvestigationMVC.ApiServices;
using PoliceInvestigationMVC.Data;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using System.Diagnostics;

namespace PoliceInvestigationMVC.Areas.Identity.Pages.Account;

public class LoginModel : PageModel
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ILogger<LoginModel> _logger;
    private readonly ApiCommunicationService _apiCommunicationService;

    public LoginModel(SignInManager<ApplicationUser> signInManager, 
        ILogger<LoginModel> logger, 
        ApiCommunicationService apiCommunicationService)
    {
        _signInManager = signInManager;
        _logger = logger;
        _apiCommunicationService = apiCommunicationService;
    }

    /// <summary>
    ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
    ///     directly from your code. This API may change or be removed in future releases.
    /// </summary>
    [BindProperty]
    public InputModel Input { get; set; } = default!;

    /// <summary>
    ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
    ///     directly from your code. This API may change or be removed in future releases.
    /// </summary>
    public IList<AuthenticationScheme>? ExternalLogins { get; set; }

    /// <summary>
    ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
    ///     directly from your code. This API may change or be removed in future releases.
    /// </summary>
    public string? ReturnUrl { get; set; }

    /// <summary>
    ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
    ///     directly from your code. This API may change or be removed in future releases.
    /// </summary>
    [TempData]
    public string? ErrorMessage { get; set; }

    /// <summary>
    ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
    ///     directly from your code. This API may change or be removed in future releases.
    /// </summary>
    public class InputModel
    {
        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        [Required]
        [EmailAddress]
        public string Email { get; set; } = default!;

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; } = default!;

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        [Display(Name = "Remember me?")]
        public bool RememberMe { get; set; }
    }

    public async Task OnGetAsync(string? returnUrl = null)
    {
        if (!string.IsNullOrEmpty(ErrorMessage))
        {
            ModelState.AddModelError(string.Empty, ErrorMessage);
        }

        returnUrl ??= Url.Content("~/");

        // Clear the existing external cookie to ensure a clean login process
        await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

        ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();

        ReturnUrl = returnUrl;
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        returnUrl ??= Url.Content("~/");

        ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();

        if (ModelState.IsValid)
        {
            // This doesn't count login failures towards account lockout
            // To enable password failures to trigger account lockout, set lockoutOnFailure: true
            var result = await _signInManager.PasswordSignInAsync(Input.Email, Input.Password, Input.RememberMe, lockoutOnFailure: false);

            if (result.Succeeded)
            {
                System.Diagnostics.Debug.WriteLine("LOGIN HANDLER: Password sign-in succeeded.");

                // Request a JWT token from the API.
                var apiLogin = await _apiCommunicationService.LoginAsync(
                    Input.Email,
                    Input.Password);

                System.Diagnostics.Debug.WriteLine(
                    $"LOGIN HANDLER: API response received: {apiLogin != null}");

                System.Diagnostics.Debug.WriteLine(
                    $"LOGIN HANDLER: API token received: {!string.IsNullOrWhiteSpace(apiLogin?.Token)}");

                // LOGIN DIAGNOSTIC
                Debug.WriteLine("========== LOGIN DIAGNOSTIC ==========");

                Debug.WriteLine($"API response received: {apiLogin != null}");

                Debug.WriteLine(
                    $"API token available: {!string.IsNullOrWhiteSpace(apiLogin?.Token)}");

                Debug.WriteLine($"MVC Session ID: {HttpContext.Session.Id}");

                Debug.WriteLine(
                    $"JWT saved: {!string.IsNullOrWhiteSpace(HttpContext.Session.GetString("JWToken"))}");

                Debug.WriteLine("======================================");

                // Ensure that the API successfully authenticated the user.
                if (apiLogin == null || string.IsNullOrWhiteSpace(apiLogin.Token))
                {
                    // Sign out of MVC if API authentication fails.
                    await _signInManager.SignOutAsync();

                    ModelState.AddModelError(
                        string.Empty,
                        "Login was unsuccessful. The API could not authenticate your account.");

                    return Page();
                }

                // Store the JWT token securely in the server-side session.
                HttpContext.Session.SetString("JWToken", apiLogin.Token);

                await HttpContext.Session.CommitAsync();

                _logger.LogInformation(
                    "LOGIN SESSION - Session ID: {SessionId}, JWT available: {TokenAvailable}",
                    HttpContext.Session.Id,
                    !string.IsNullOrWhiteSpace(HttpContext.Session.GetString("JWToken")));

                var savedToken = HttpContext.Session.GetString("JWToken");

                _logger.LogInformation(
                    "JWT session check after login: {TokenSaved}",
                    !string.IsNullOrWhiteSpace(savedToken));

                // Store the user's API roles in the session.
                HttpContext.Session.SetString(
                    "UserRoles",
                    string.Join(",", apiLogin.Roles));

                // Explicitly commit the session before redirecting.
                await HttpContext.Session.CommitAsync();

                _logger.LogInformation("User logged in successfully.");

                return LocalRedirect(returnUrl);
            }
            if (result.RequiresTwoFactor)
            {
                return RedirectToPage("./LoginWith2fa", new { ReturnUrl = returnUrl, RememberMe = Input.RememberMe });
            }
            if (result.IsLockedOut)
            {
                _logger.LogWarning("User account locked out.");
                return RedirectToPage("./Lockout");
            }
            else
            {
                ModelState.AddModelError(string.Empty, "Invalid login attempt.");
                return Page();
            }
        }

        // If we got this far, something failed, redisplay form
        return Page();
    }
}
