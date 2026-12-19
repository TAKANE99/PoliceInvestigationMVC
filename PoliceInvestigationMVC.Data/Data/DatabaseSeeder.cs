using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PoliceInvestigationMVC.Models;
using System.Security.Claims;

namespace PoliceInvestigationMVC.Data.Data;

public static class DatabaseSeeder
{
    private const string MustChangePasswordClaim = "MustChangePassword";
    private const string TemporaryPassword = "Station@12345"; 

    public static async Task SeedAsync(IServiceProvider services)
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

        // 1. Create the required application roles.
        string[] roles = { "Administrator", "PoliceOfficer" };

        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(
                    new IdentityRole(role));

                if (!result.Succeeded)
                    throw new Exception(string.Join("; ",
                        result.Errors.Select(e => e.Description)));
            }
        }

        // 2. Define the three police stations.
        var stations = new List<PoliceStation>
        {
            new()
            {
                Name = "Mamelodi Police Station",
                StationCode = "MAM001",
                Location = "Mamelodi, Pretoria",
                Province = "Gauteng",
                ContactNumber = "0128018600",
                StationCommander = "Captain Sample"
            },
            new()
            {
                Name = "Hatfield Police Station",
                StationCode = "HAT001",
                Location = "Hatfield, Pretoria",
                Province = "Gauteng",
                ContactNumber = "0123661700",
                StationCommander = "Captain Example"
            },
            new()
            {
                Name = "Sandton Police Station",
                StationCode = "SAN001",
                Location = "Sandton, Johannesburg",
                Province = "Gauteng",
                ContactNumber = "0117224200",
                StationCommander = "Captain Demo"
            }
        };

        // 3. Insert stations that do not already exist.
        foreach (var station in stations)
        {
            bool exists = await context.PoliceStations
                .AnyAsync(s => s.StationCode == station.StationCode);

            if (!exists)
                context.PoliceStations.Add(station);
        }

        await context.SaveChangesAsync();

        // 4. Create one Administrator account for each station.
        var stationAdministrators = new[]
        {
            new
            {
                StationCode = "MAM001",
                Email = "mamelodi.admin@police.local"
            },
            new
            {
                StationCode = "HAT001",
                Email = "hatfield.admin@police.local"
            },
            new
            {
                StationCode = "SAN001",
                Email = "sandton.admin@police.local"
            }
        };

        foreach (var item in stationAdministrators)
        {
            var station = await context.PoliceStations
                .FirstAsync(s => s.StationCode == item.StationCode);

            var user = await userManager.FindByEmailAsync(item.Email);
            bool isNewUser = user == null;

            if (isNewUser)
            {
                user = new ApplicationUser
                {
                    UserName = item.Email,
                    Email = item.Email,
                    EmailConfirmed = true,
                    StationId = station.Id
                };

                var createResult = await userManager.CreateAsync(
                    user, TemporaryPassword);

                if (!createResult.Succeeded)
                {
                    throw new Exception(string.Join("; ",
                        createResult.Errors.Select(e => e.Description)));
                }
            }
            else if (user!.StationId != station.Id)
            {
                user.StationId = station.Id;

                var updateResult = await userManager.UpdateAsync(user);

                if (!updateResult.Succeeded)
                {
                    throw new Exception(string.Join("; ",
                        updateResult.Errors.Select(e => e.Description)));
                }
            }

            // Give the station administrator the existing Administrator role.
            if (!await userManager.IsInRoleAsync(user!, "Administrator"))
            {
                var roleResult = await userManager.AddToRoleAsync(
                    user!, "Administrator");

                if (!roleResult.Succeeded)
                {
                    throw new Exception(string.Join("; ",
                        roleResult.Errors.Select(e => e.Description)));
                }
            }

            // Require a password change only when the account is first created.
            if (isNewUser)
            {
                var claimResult = await userManager.AddClaimAsync(
                    user!,
                    new Claim(MustChangePasswordClaim, "true"));

                if (!claimResult.Succeeded)
                {
                    throw new Exception(string.Join("; ",
                        claimResult.Errors.Select(e => e.Description)));
                }
            }
        }

        // 5. Disable the old global Administrator login.
        // Keep the account, but remove its Administrator role.
        var oldAdmin = await userManager.FindByEmailAsync(
            "admin@police.local");

        if (oldAdmin != null &&
            await userManager.IsInRoleAsync(oldAdmin, "Administrator"))
        {
            var removeResult = await userManager.RemoveFromRoleAsync(
                oldAdmin, "Administrator");

            if (!removeResult.Succeeded)
            {
                throw new Exception(string.Join("; ",
                    removeResult.Errors.Select(e => e.Description)));
            }
        }
    }
}