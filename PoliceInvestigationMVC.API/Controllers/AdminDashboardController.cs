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
    [ApiExplorerSettings(IgnoreApi = true)]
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
            var dashboard = new AdminDashboardDto
            {
                TotalCases = await _context.Investigations.CountAsync(),

                OpenCases = await _context.Investigations.CountAsync(
                    i => i.Status == "Open" ||
                         i.Status == "In Progress"),

                ClosedCases = await _context.Investigations.CountAsync(
                    i => i.Status == "Closed"),

                UnassignedCases = await _context.Investigations.CountAsync(
                    i => i.InvestigatingOfficerId == null),

                TotalOfficers = await _context.PoliceOfficers.CountAsync(),

                TotalStations = await _context.PoliceStations.CountAsync(),

                UnassignedInvestigations = await _context.Investigations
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
