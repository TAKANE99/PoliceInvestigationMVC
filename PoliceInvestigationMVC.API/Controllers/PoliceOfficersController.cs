using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoliceInvestigationMVC.API.DTOs;
using PoliceInvestigationMVC.Data;
using PoliceInvestigationMVC.Models;
using System.Security.Claims;
using System.Security.Cryptography;

namespace PoliceInvestigationMVC.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class PoliceOfficersController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public PoliceOfficersController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager)
        {
            _context = context;
            _userManager = userManager;
            _roleManager = roleManager;
        }

        private async Task<int?> GetCurrentStationIdAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
                return null;

            // Station Administrator: get station from ApplicationUser.
            if (User.IsInRole("Administrator"))
            {
                return await _context.Users
                    .Where(u => u.Id == userId)
                    .Select(u => u.StationId)
                    .FirstOrDefaultAsync();
            }

            // Police Officer: get station from their PoliceOfficer record.
            return await _context.PoliceOfficers
                .Where(o => o.ApplicationUserId == userId)
                .Select(o => (int?)o.StationId)
                .FirstOrDefaultAsync();
        }

        // GET: api/PoliceOfficers
        // GET: api/PoliceOfficers?stationId=1011
        [HttpGet]
        public async Task<ActionResult<List<PoliceOfficerDto>>> GetPoliceOfficers(
            [FromQuery] int? stationId)
        {
            var currentStationId = await GetCurrentStationIdAsync();

            if (currentStationId == null)
                return Forbid();

            var query = _context.PoliceOfficers
                .AsNoTracking()
                .Include(o => o.Station)
                .Where(o => o.StationId == currentStationId.Value);

            // A requested station must match the user's own station.
            if (stationId.HasValue && stationId.Value != currentStationId.Value)
                return NotFound();

            var officers = await query
                .OrderBy(o => o.Name)
                .Select(o => new PoliceOfficerDto
                {
                    Id = o.Id,
                    ServiceNumber = o.ServiceNumber,
                    Name = o.Name,
                    Rank = o.Rank,
                    StationId = o.StationId,
                    StationName = o.Station != null
                        ? o.Station.Name
                        : "No station assigned",
                    ContactNumber = o.ContactNumber,
                    Email = o.Email,
                    EmploymentStatus = o.EmploymentStatus
                })
                .ToListAsync();

            return Ok(officers);
        }

        // GET: api/PoliceOfficers/5
        [HttpGet("{id:int}")]
        public async Task<ActionResult<PoliceOfficerDto>> GetPoliceOfficer(int id)
        {
            var currentStationId = await GetCurrentStationIdAsync();

            if (currentStationId == null)
                return Forbid();

            var officer = await _context.PoliceOfficers
                .AsNoTracking()
                .Where(o => o.Id == id &&
                            o.StationId == currentStationId.Value)
                .Select(o => new PoliceOfficerDto
                {
                    Id = o.Id,
                    ServiceNumber = o.ServiceNumber,
                    Name = o.Name,
                    Rank = o.Rank,
                    StationId = o.StationId,
                    StationName = o.Station != null
                        ? o.Station.Name
                        : "No station assigned",
                    ContactNumber = o.ContactNumber,
                    Email = o.Email,
                    EmploymentStatus = o.EmploymentStatus
                })
                .FirstOrDefaultAsync();

            if (officer == null)
            {
                return NotFound(new
                {
                    message = "Police officer not found."
                });
            }

            return Ok(officer);
        }

        // POST: api/PoliceOfficers
        // Creates an officer and their Identity login account.
        [HttpPost]
        [Authorize(Roles = "Administrator")]
        public async Task<ActionResult<CreatePoliceOfficerResponseDto>>
            CreatePoliceOfficer(CreatePoliceOfficerDto dto)
        {
            // Identify the station belonging to the logged-in Administrator.
            var currentStationId = await GetCurrentStationIdAsync();

            if (currentStationId == null)
            {
                return Forbid();
            }

            // Check whether the service number already exists.
            bool serviceNumberExists = await _context.PoliceOfficers
                .AnyAsync(o => o.ServiceNumber == dto.ServiceNumber);

            if (serviceNumberExists)
            {
                return Conflict(new
                {
                    message = "This service number is already registered."
                });
            }

            // Check whether the email is already used by an Identity account.
            var existingUser = await _userManager.FindByEmailAsync(dto.Email);

            if (existingUser != null)
            {
                return Conflict(new
                {
                    message = "An account with this email address already exists."
                });
            }

            // Check whether the selected police station exists.
            var station = await _context.PoliceStations
                .FirstOrDefaultAsync(s => s.Id == currentStationId.Value);

            if (station == null)
            {
                return BadRequest(new
                {
                    message = "The selected police station does not exist."
                });
            }

            // Ensure the PoliceOfficer role exists.
            const string officerRole = "PoliceOfficer";

            if (!await _roleManager.RoleExistsAsync(officerRole))
            {
                var roleResult = await _roleManager.CreateAsync(
                    new IdentityRole(officerRole));

                if (!roleResult.Succeeded)
                {
                    return StatusCode(500, new
                    {
                        message = "Unable to prepare the PoliceOfficer role."
                    });
                }
            }

            // Generate a secure temporary password.
            string temporaryPassword = GenerateTemporaryPassword();

            // Start a database transaction so the account and officer
            // record are created together.
            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            ApplicationUser? user = null;

            try
            {
                user = new ApplicationUser
                {
                    UserName = dto.Email,
                    Email = dto.Email,
                    PhoneNumber = dto.ContactNumber,
                    EmailConfirmed = true
                };

                var createUserResult = await _userManager.CreateAsync(
                    user,
                    temporaryPassword);

                if (!createUserResult.Succeeded)
                {
                    await transaction.RollbackAsync();

                    return BadRequest(new
                    {
                        message = string.Join(
                            "; ",
                            createUserResult.Errors.Select(e => e.Description))
                    });
                }

                // Assign the PoliceOfficer role.
                var roleAssignmentResult = await _userManager.AddToRoleAsync(
                    user,
                    officerRole);

                // Require the officer to change the temporary password
                // before receiving normal system access.
                var claimResult = await _userManager.AddClaimAsync(
                    user,
                    new Claim("MustChangePassword", "true"));

                if (!claimResult.Succeeded)
                {
                    await transaction.RollbackAsync();

                    return StatusCode(500, new
                    {
                        message = "Unable to apply the temporary password restriction."
                    });
                }

                if (!roleAssignmentResult.Succeeded)
                {
                    await transaction.RollbackAsync();

                    return StatusCode(500, new
                    {
                        message = "The account was created but the role could not be assigned. Please try again."
                    });
                }

                // Create the Police Officer record and link the login account.
                var officer = new PoliceOfficer
                {
                    ServiceNumber = dto.ServiceNumber,
                    Name = dto.Name,
                    Rank = dto.Rank,
                    StationId = currentStationId.Value,
                    ContactNumber = dto.ContactNumber,
                    Email = dto.Email,
                    EmploymentStatus = dto.EmploymentStatus,
                    ApplicationUserId = user.Id
                };

                _context.PoliceOfficers.Add(officer);

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                // Return the temporary credentials once to the Administrator.
                var result = new CreatePoliceOfficerResponseDto
                {
                    Id = officer.Id,
                    Name = officer.Name,
                    ServiceNumber = officer.ServiceNumber,
                    Email = user.Email!,
                    Role = officerRole,
                    TemporaryPassword = temporaryPassword,
                    Message = "Police Officer account created successfully."
                };

                return CreatedAtAction(
                    nameof(GetPoliceOfficer),
                    new { id = officer.Id },
                    result);
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();

                return StatusCode(500, new
                {
                    message = "An error occurred while creating the Police Officer account. No new account or officer record was committed."
                });
            }
        }

        // Generates a password that satisfies the usual Identity password rules.
        private static string GenerateTemporaryPassword()
        {
            const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
            const string lower = "abcdefghijkmnopqrstuvwxyz";
            const string digits = "23456789";
            const string special = "!@#$%&*";

            string password =
                upper[RandomNumberGenerator.GetInt32(upper.Length)].ToString() +
                lower[RandomNumberGenerator.GetInt32(lower.Length)] +
                digits[RandomNumberGenerator.GetInt32(digits.Length)] +
                special[RandomNumberGenerator.GetInt32(special.Length)];

            string allCharacters = upper + lower + digits + special;

            while (password.Length < 14)
            {
                password += allCharacters[
                    RandomNumberGenerator.GetInt32(allCharacters.Length)];
            }

            return new string(password
                .OrderBy(_ => RandomNumberGenerator.GetInt32(int.MaxValue))
                .ToArray());
        }

        // PUT: api/PoliceOfficers/5
        [HttpPut("{id:int}")]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> UpdatePoliceOfficer(
            int id,
            UpdatePoliceOfficerDto dto)
        {
            var currentStationId = await GetCurrentStationIdAsync();

            if (currentStationId == null)
            {
                return Forbid();
            }

            var officer = await _context.PoliceOfficers
                .FirstOrDefaultAsync(o =>
                o.Id == id &&
                o.StationId == currentStationId.Value);

            if (officer == null)
            {
                return NotFound(new
                {
                    message = "Police officer not found."
                });
            }

            bool serviceNumberExists = await _context.PoliceOfficers
                .AnyAsync(o =>
                    o.ServiceNumber == dto.ServiceNumber &&
                    o.Id != id);

            if (serviceNumberExists)
            {
                return Conflict(new
                {
                    message = "This service number is already registered."
                });
            }

            var stationExists = await _context.PoliceStations
                .AnyAsync(s => s.Id == currentStationId.Value);

            if (dto.StationId != currentStationId.Value)
            {
                return BadRequest(new
                {
                    message = "You can only assign officers to your own police station."
                });
            }

            if (!stationExists)
            {
                return BadRequest(new
                {
                    message = "The selected police station does not exist."
                });
            }

            officer.ServiceNumber = dto.ServiceNumber;
            officer.Name = dto.Name;
            officer.Rank = dto.Rank;
            officer.StationId = dto.StationId;
            officer.ContactNumber = dto.ContactNumber;
            officer.Email = dto.Email;
            officer.EmploymentStatus = dto.EmploymentStatus;

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // DELETE: api/PoliceOfficers/5
        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> DeletePoliceOfficer(int id)
        {
            var currentStationId = await GetCurrentStationIdAsync();

            if (currentStationId == null)
            {
                return Forbid();
            }

            var officer = await _context.PoliceOfficers
                .Include(o => o.InvestigationOfficers)
                .FirstOrDefaultAsync(o =>
                o.Id == id &&
                o.StationId == currentStationId.Value);

            if (officer == null)
            {
                return NotFound(new
                {
                    message = "Police officer not found."
                });
            }

            bool hasInvestigations = await _context.Investigations
                .AnyAsync(i => i.InvestigatingOfficerId == id);

            bool hasTeamAssignments =
                officer.InvestigationOfficers.Any();

            if (hasInvestigations || hasTeamAssignments)
            {
                return Conflict(new
                {
                    message = "This officer cannot be deleted because they are assigned to investigations or investigation teams. Remove those assignments first."
                });
            }

            _context.PoliceOfficers.Remove(officer);

            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
