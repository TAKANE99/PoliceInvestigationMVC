using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoliceInvestigationMVC.API.DTOs;
using PoliceInvestigationMVC.Data;

namespace PoliceInvestigationMVC.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "PoliceOfficer")]
    public class OfficerDashboardController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public OfficerDashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<OfficerDashboardDto>> GetDashboard()
        {
            // Identify the logged-in user from the JWT.
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            // Find the officer linked to the logged-in account.
            var officer = await _context.PoliceOfficers
                .Include(o => o.Station)
                .FirstOrDefaultAsync(
                    o => o.ApplicationUserId == userId);

            if (officer == null)
            {
                return Forbid();
            }

            // Retrieve only investigations assigned to this officer.
            var investigations = await _context.Investigations
                .Where(i => i.InvestigatingOfficerId == officer.Id)
                .OrderByDescending(i => i.DateCreated)
                .ToListAsync();

            var dashboard = new OfficerDashboardDto
            {
                OfficerName = officer.Name,
                ServiceNumber = officer.ServiceNumber,
                Rank = officer.Rank,
                StationName = officer.Station?.Name,
                ContactNumber = officer.ContactNumber,
                Email = officer.Email,

                TotalCases = investigations.Count,

                OpenCases = investigations.Count(
                    i => i.Status == "Open"),

                ClosedCases = investigations.Count(
                    i => i.Status == "Closed"),

                Investigations = investigations.Select(i =>
                    new InvestigationDto
                    {
                        Id = i.Id,
                        CaseNumber = i.CaseNumber,
                        Complainant = i.Complainant,
                        CrimeCategory = i.CrimeCategory,
                        Title = i.Title,
                        Description = i.Description,
                        Status = i.Status,
                        IsReviewed = i.IsReviewed,
                        CaseType = i.CaseType,
                        Priority = i.Priority,
                        DateCreated = i.DateCreated,
                        InvestigatingOfficerId =
                            i.InvestigatingOfficerId
                    }).ToList()
            };

            return Ok(dashboard);
        }
    }
}