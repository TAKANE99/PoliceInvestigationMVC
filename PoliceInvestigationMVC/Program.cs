using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PoliceInvestigationMVC.ApiServices;
using PoliceInvestigationMVC.Data;

//Creates the application builder and loads configuration and services. 
var builder = WebApplication.CreateBuilder(args);

// Register HttpClient to communicate with the Web API.
builder.Services.AddHttpClient("PoliceInvestigationAPI", client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["ApiSettings:BaseUrl"]!);
});

// Register the API communication service.
builder.Services.AddScoped<ApiCommunicationService>();

// Registers the MVC database context temporarily during migration.
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sqlOptions =>
            sqlOptions.MigrationsAssembly("PoliceInvestigationMVC")));

// Registers MVC controllers, views and Razor Pages services.
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

// Register distributed memory cache for session storage.
builder.Services.AddDistributedMemoryCache();

// Allows services to access the current HTTP context.
builder.Services.AddHttpContextAccessor();

// Configure server-side session to retain the API JWT token.
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(60);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
});

// Configures Identity password requirements and application roles.
builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
{
    // Password must contain at least 8 characters.
    options.Password.RequiredLength = 8;

    // Require a number, uppercase, lowercase and special character.
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = true;

    options.SignIn.RequireConfirmedAccount = false;
})
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

// Configures the login and access-denied pages for the application.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Identity/Account/Login";
    options.AccessDeniedPath = "/Identity/Account/AccessDenied";
});

//Builds the application using the registered services and configuration.
var app = builder.Build();

// Configures error handling and security settings for the application.
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Configures HTTPS, static files, routing, authentication and authorization.
app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();

app.UseAuthentication();

// Prevent users with temporary passwords from accessing other pages.
app.Use(async (context, next) =>
{
    var mustChangePassword =
        context.Session.GetString("MustChangePassword");

    if (context.User.Identity?.IsAuthenticated == true &&
        string.Equals(mustChangePassword, "True",
            StringComparison.OrdinalIgnoreCase))
    {
        var currentPath = context.Request.Path;

        var allowedPaths = new[]
        {
            "/Identity/Account/ChangeTemporaryPassword",
            "/Identity/Account/Logout"
        };

        var isAllowedPath = allowedPaths.Any(path =>
            currentPath.Equals(path,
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



// Defines the default route and enables Razor Pages routing..
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages();

// Start the application and listen for incoming HTTP requests.
app.Run();
