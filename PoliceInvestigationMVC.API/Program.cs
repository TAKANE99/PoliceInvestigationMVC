using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using PoliceInvestigationMVC.Data;
using Microsoft.OpenApi.Models;
using System.Text;
using PoliceInvestigationMVC.Services.Interfaces;
using PoliceInvestigationMVC.Services.Implementations;
using PoliceInvestigationMVC.Data.Data;

var builder = WebApplication.CreateBuilder(args);

// Register API controllers.
builder.Services.AddControllers();

// ependency injection
builder.Services.AddScoped<IInvestigationService, InvestigationService>();

// The API is configured to connect to SQL Server using DefaultConnection
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sqlOptions => sqlOptions.MigrationsAssembly("PoliceInvestigationMVC.Data")));

// Allows the API to use the existing Identity users and roles stored in your SQL Server database.
builder.Services.AddIdentityCore<ApplicationUser>(options =>
{
    // Password requirements
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = true;

    // Email confirmation is not currently required for sign-in.
    options.SignIn.RequireConfirmedAccount = false;
})
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// Read JWT settings from configuration and User Secrets.
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("JWT signing key is missing.");
// Read the expected token issuer and audience from configuration.
var jwtIssuer = builder.Configuration["Jwt:Issuer"];
var jwtAudience = builder.Configuration["Jwt:Audience"];

// Configure JWT authentication.
builder.Services.AddAuthentication(options =>
{
    // Use JWT Bearer authentication to identify the caller.
    options.DefaultAuthenticateScheme =
        JwtBearerDefaults.AuthenticationScheme;
    // Use JWT Bearer authentication when a request requires
    options.DefaultChallengeScheme =
        JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    // Define the rules used to validate incoming JWT tokens.
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,

        ValidIssuer = jwtIssuer,
        ValidAudience = jwtAudience,

        // Convert the configured secret key into a signing key
        // that can be used to validate the token signature.
        IssuerSigningKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(jwtKey)),

        // Tell ASP.NET Core which claim represents the user's role.
        RoleClaimType = System.Security.Claims.ClaimTypes.Role,

        // Do not allow extra time beyond the token's expiry time.
        ClockSkew = TimeSpan.Zero,

    };

    // TEMPORARY: Identify why incoming JWT tokens are rejected.
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var hasBearerToken =
                context.Request.Headers.Authorization
                    .ToString()
                    .StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase);

            Console.WriteLine(
                $"JWT DIAGNOSTIC - Bearer token received: {hasBearerToken}");

            return Task.CompletedTask;
        },

        OnAuthenticationFailed = context =>
        {
            Console.WriteLine(
                $"JWT DIAGNOSTIC - Authentication failed: {context.Exception.Message}");

            return Task.CompletedTask;
        },

        OnTokenValidated = context =>
        {
            var email = context.Principal?.Identity?.Name ?? "Not identified";

            var roles = context.Principal?
                .FindAll(System.Security.Claims.ClaimTypes.Role)
                .Select(c => c.Value);

            Console.WriteLine(
                $"JWT DIAGNOSTIC - Token validated. Identity: {email}");

            Console.WriteLine(
                $"JWT DIAGNOSTIC - Roles: {string.Join(", ", roles ?? Enumerable.Empty<string>())}");

            return Task.CompletedTask;
        },

        OnChallenge = context =>
        {
            Console.WriteLine(
                $"JWT DIAGNOSTIC - Challenge. Error: {context.Error}; Description: {context.ErrorDescription}");

            return Task.CompletedTask;
        }
    };
});

// Register authorization services.
builder.Services.AddAuthorization();

// Register API endpoint metadata services.
builder.Services.AddEndpointsApiExplorer();

// Configure Swagger to document the API and support JWT authentication.
builder.Services.AddSwaggerGen(options =>
{
    // Define JWT Bearer authentication in Swagger.
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter your JWT token here."
    });

    // Tell Swagger that protected API endpoints require
    // the Bearer token defined above.
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// Build the application using the registered services
// and configuration.
var app = builder.Build();

// Seed the database from the API.
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    await DatabaseSeeder.SeedAsync(services);
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Redirect HTTP requests to HTTPS for secure communication.
app.UseHttpsRedirection();

// Authentication must come before authorization.
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();