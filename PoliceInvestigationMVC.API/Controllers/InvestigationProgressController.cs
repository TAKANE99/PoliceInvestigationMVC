using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoliceInvestigationMVC.API.DTOs;
using PoliceInvestigationMVC.Data;
using PoliceInvestigationMVC.Models;

namespace PoliceInvestigationMVC.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Administrator,PoliceOfficer")]
    public class InvestigationProgressController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public InvestigationProgressController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        // Finds the PoliceOfficer record linked to the logged-in account.
        private async Task<PoliceOfficer?> GetLoggedInOfficerAsync()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return null;
            }

            return await _context.PoliceOfficers
                .FirstOrDefaultAsync(o =>
                    o.ApplicationUserId == userId);
        }

        // GET: api/InvestigationProgress/investigation/10
        // Only the lead investigating officer can open the progress form.
        [HttpGet("investigation/{investigationId:int}")]
        [Authorize(Roles = "PoliceOfficer")]
        public async Task<ActionResult<InvestigationProgressContextDto>>
            GetInvestigationForProgress(int investigationId)
        {
            var officer = await GetLoggedInOfficerAsync();

            if (officer == null)
            {
                return Forbid();
            }

            var investigation = await _context.Investigations
                .FirstOrDefaultAsync(i =>
                    i.Id == investigationId &&
                    i.InvestigatingOfficerId == officer.Id);

            if (investigation == null)
            {
                return NotFound();
            }

            return Ok(new InvestigationProgressContextDto
            {
                InvestigationId = investigation.Id,
                CaseNumber = investigation.CaseNumber,
                Title = investigation.Title
            });
        }

        // POST: api/InvestigationProgress
        // Record progress for an investigation.
        [HttpPost]
        [Authorize(Roles = "PoliceOfficer")]
        public async Task<ActionResult<InvestigationProgressDto>>
            CreateProgress(CreateInvestigationProgressDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var officer = await GetLoggedInOfficerAsync();

            if (officer == null)
            {
                return Forbid();
            }

            // Preserve the existing rule: only the lead officer
            // can record investigation progress.
            var investigation = await _context.Investigations
                .FirstOrDefaultAsync(i =>
                    i.Id == dto.InvestigationId &&
                    i.InvestigatingOfficerId == officer.Id);

            if (investigation == null)
            {
                return NotFound();
            }

            var progress = new InvestigationProgress
            {
                InvestigationId = investigation.Id,
                PoliceOfficerId = officer.Id,
                ActivityType = dto.ActivityType,
                Description = dto.Description,
                ActivityDate = DateTime.Now,
                DateRecorded = DateTime.Now
            };

            _context.InvestigationProgressRecords.Add(progress);

            // Automatically update the investigation status
            // when work begins.
            if (investigation.Status == "Open")
            {
                investigation.Status = "In Progress";
            }

            await _context.SaveChangesAsync();

            var result = new InvestigationProgressDto
            {
                Id = progress.Id,
                InvestigationId = progress.InvestigationId,
                PoliceOfficerId = progress.PoliceOfficerId,
                ActivityType = progress.ActivityType,
                Description = progress.Description,
                ActivityDate = progress.ActivityDate,
                DateRecorded = progress.DateRecorded,
                PoliceOfficerName = officer.Name,
                CaseNumber = investigation.CaseNumber,
                InvestigationTitle = investigation.Title
            };

            return Ok(result);
        }

        // GET: api/InvestigationProgress/history/10
        // Administrators and assigned officers can view progress history.
        [HttpGet("history/{investigationId:int}")]
        public async Task<ActionResult<IEnumerable<InvestigationProgressDto>>>
            GetProgressHistory(int investigationId)
        {
            var investigation = await _context.Investigations
                .FirstOrDefaultAsync(i => i.Id == investigationId);

            if (investigation == null)
            {
                return NotFound();
            }

            // Administrators can view any investigation's history.
            if (User.IsInRole("PoliceOfficer"))
            {
                var officer = await GetLoggedInOfficerAsync();

                if (officer == null)
                {
                    return Forbid();
                }

                // The lead officer and assigned team members
                // are allowed to view the progress history.
                bool isAssigned =
                    investigation.InvestigatingOfficerId == officer.Id ||
                    await _context.InvestigationOfficers.AnyAsync(io =>
                        io.InvestigationId == investigation.Id &&
                        io.PoliceOfficerId == officer.Id);

                if (!isAssigned)
                {
                    return Forbid();
                }
            }

            var progressUpdates = await _context.InvestigationProgressRecords
                .Include(p => p.PoliceOfficer)
                .Where(p => p.InvestigationId == investigation.Id)
                .OrderByDescending(p => p.ActivityDate)
                .Select(p => new InvestigationProgressDto
                {
                    Id = p.Id,
                    InvestigationId = p.InvestigationId,
                    PoliceOfficerId = p.PoliceOfficerId,
                    ActivityType = p.ActivityType,
                    Description = p.Description,
                    ActivityDate = p.ActivityDate,
                    DateRecorded = p.DateRecorded,
                    PoliceOfficerName = p.PoliceOfficer != null
                        ? p.PoliceOfficer.Name
                        : "Unknown",
                    CaseNumber = investigation.CaseNumber,
                    InvestigationTitle = investigation.Title
                })
                .ToListAsync();

            return Ok(progressUpdates);
        }
    }
}
