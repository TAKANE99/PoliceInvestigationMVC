using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoliceInvestigationMVC.API.DTOs;
using PoliceInvestigationMVC.Data;

namespace PoliceInvestigationMVC.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Administrator")]
    public class AdminDashboardController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public AdminDashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<AdminDashboardDto>> GetDashboard()
        {
            // Get the logged-in Administrator's Identity ID.
            var userId = User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            // Retrieve the Administrator's assigned police station.
            var stationId = await _context.Users
                .Where(u => u.Id == userId)
                .Select(u => u.StationId)
                .FirstOrDefaultAsync();

            if (!stationId.HasValue)
            {
                return Forbid();
            }

            // Restrict all investigation statistics to this station.
            var stationCases = _context.Investigations
                .Where(i => i.StationId == stationId.Value);

            var dashboard = new AdminDashboardDto
            {
                TotalCases = await stationCases.CountAsync(),

                OpenCases = await stationCases.CountAsync(
                    i => i.Status == "Open" ||
                         i.Status == "In Progress"),

                ClosedCases = await stationCases.CountAsync(
                    i => i.Status == "Closed"),

                UnassignedCases = await stationCases.CountAsync(
                    i => i.InvestigatingOfficerId == null),

                // Count only officers belonging to this station.
                TotalOfficers = await _context.PoliceOfficers.CountAsync(
                    o => o.StationId == stationId.Value),

                // Each Administrator belongs to one station.
                TotalStations = 1,

                // Show only unassigned cases belonging to this station.
                UnassignedInvestigations = await stationCases
                    .Where(i => i.InvestigatingOfficerId == null)
                    .OrderByDescending(i => i.DateCreated)
                    .Select(i => new UnassignedInvestigationDto
                    {
                        Id = i.Id,
                        CaseNumber = i.CaseNumber,
                        Title = i.Title,
                        CrimeCategory = i.CrimeCategory,
                        DateCreated = i.DateCreated
                    })
                    .ToListAsync()
            };

            return Ok(dashboard);
        }
    }
}
