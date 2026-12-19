using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using PoliceInvestigationMVC.ApiServices;

var builder = WebApplication.CreateBuilder(args);

// Register HttpClient for communication with the Web API.
builder.Services.AddHttpClient("PoliceInvestigationAPI", client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["ApiSettings:BaseUrl"]!);
});

// Register API communication service.
builder.Services.AddScoped<ApiCommunicationService>();

// Register MVC controllers, views and Razor Pages.
builder.Services.AddControllersWithViews()
    .ConfigureApplicationPartManager(manager =>
    {
        var apiAssemblyName =
            typeof(PoliceInvestigationMVC.API.Controllers.EvidencesController)
                .Assembly.GetName().Name;

        var apiParts = manager.ApplicationParts
            .Where(part => part.Name == apiAssemblyName)
            .ToList();

        foreach (var part in apiParts)
        {
            manager.ApplicationParts.Remove(part);
        }
    });

builder.Services.AddRazorPages();

// Configure distributed memory cache and session.
builder.Services.AddDistributedMemoryCache();
builder.Services.AddHttpContextAccessor();

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(60);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
});

// Configure cookie authentication using the same scheme
// referenced by the existing Login and Logout pages.
builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme =
            IdentityConstants.ApplicationScheme;

        options.DefaultSignInScheme =
            IdentityConstants.ApplicationScheme;

        options.DefaultChallengeScheme =
            IdentityConstants.ApplicationScheme;
    })
    .AddCookie(IdentityConstants.ApplicationScheme, options =>
    {
        options.LoginPath = "/Identity/Account/Login";
        options.AccessDeniedPath = "/Identity/Account/AccessDenied";

        options.ExpireTimeSpan = TimeSpan.FromHours(1);
        options.SlidingExpiration = true;

        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    });

// Register authorization and role-based access.
builder.Services.AddAuthorization();

var app = builder.Build();

// Configure error handling.
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Configure the HTTP request pipeline.
app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();

app.UseAuthentication();

// Restrict users who must change their temporary password.
app.Use(async (context, next) =>
{
    var mustChangePassword =
        context.Session.GetString("MustChangePassword");

    if (context.User.Identity?.IsAuthenticated == true &&
        string.Equals(
            mustChangePassword,
            "True",
            StringComparison.OrdinalIgnoreCase))
    {
        var currentPath = context.Request.Path;

        var allowedPaths = new[]
        {
            "/Identity/Account/ChangeTemporaryPassword",
            "/Identity/Account/Logout"
        };

        var isAllowedPath = allowedPaths.Any(path =>
            currentPath.Equals(
                path,
                StringComparison.OrdinalIgnoreCase));

        if (!isAllowedPath)
        {
            context.Response.Redirect(
                "/Identity/Account/ChangeTemporaryPassword");

            return;
        }
    }

    await next();
});

app.UseAuthorization();

// Configure MVC and Razor Pages routes.
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages();

app.Run();