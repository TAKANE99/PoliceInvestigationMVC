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
    [Authorize]
    public class InvestigationOfficersController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public InvestigationOfficersController(ApplicationDbContext context)
        {
            _context = context;
        }

        private static readonly string[] AllowedRoles =
        {
            "Team Leader",
            "Lead Investigator",
            "Team Member",
            "Evidence Officer"
        };

        // GET: api/InvestigationOfficers
        // Retrieve all investigation team assignments.
        [HttpGet]
        public async Task<ActionResult<IEnumerable<InvestigationOfficerDto>>> GetAssignments()
        {
            var assignments = await _context.InvestigationOfficers
                .Include(io => io.Investigation)
                .Include(io => io.PoliceOfficer)
                .Select(io => new InvestigationOfficerDto
                {
                    InvestigationId = io.InvestigationId,
                    PoliceOfficerId = io.PoliceOfficerId,
                    TeamRole = io.TeamRole,
                    AssignedDate = io.AssignedDate,
                    CaseNumber = io.Investigation!.CaseNumber,
                    InvestigationTitle = io.Investigation.Title,
                    PoliceOfficerName = io.PoliceOfficer!.Name
                })
                .ToListAsync();

            return Ok(assignments);
        }

        // GET: api/InvestigationOfficers/{investigationId}/{policeOfficerId}
        // Retrieve one assignment using its composite key.
        [HttpGet("{investigationId:int}/{policeOfficerId:int}")]
        public async Task<ActionResult<InvestigationOfficerDto>> GetAssignment(
            int investigationId,
            int policeOfficerId)
        {
            var assignment = await _context.InvestigationOfficers
                .Include(io => io.Investigation)
                .Include(io => io.PoliceOfficer)
                .FirstOrDefaultAsync(io =>
                    io.InvestigationId == investigationId &&
                    io.PoliceOfficerId == policeOfficerId);

            if (assignment == null)
            {
                return NotFound();
            }

            return Ok(new InvestigationOfficerDto
            {
                InvestigationId = assignment.InvestigationId,
                PoliceOfficerId = assignment.PoliceOfficerId,
                TeamRole = assignment.TeamRole,
                AssignedDate = assignment.AssignedDate,
                CaseNumber = assignment.Investigation?.CaseNumber,
                InvestigationTitle = assignment.Investigation?.Title,
                PoliceOfficerName = assignment.PoliceOfficer?.Name
            });
        }

        // POST: api/InvestigationOfficers
        // Assign an officer to an investigation.
        [HttpPost]
        public async Task<ActionResult<InvestigationOfficerDto>> CreateAssignment(
            CreateInvestigationOfficerDto dto)
        {
            if (!AllowedRoles.Contains(dto.TeamRole))
            {
                return BadRequest("Please select a valid team role.");
            }

            bool investigationExists = await _context.Investigations
                .AnyAsync(i => i.Id == dto.InvestigationId);

            bool officerExists = await _context.PoliceOfficers
                .AnyAsync(o => o.Id == dto.PoliceOfficerId);

            if (!investigationExists || !officerExists)
            {
                return BadRequest(
                    "Please select a valid investigation and police officer.");
            }

            bool alreadyAssigned = await _context.InvestigationOfficers
                .AnyAsync(io =>
                    io.InvestigationId == dto.InvestigationId &&
                    io.PoliceOfficerId == dto.PoliceOfficerId);

            if (alreadyAssigned)
            {
                return Conflict(
                    "This officer is already assigned to this investigation.");
            }

            var assignment = new InvestigationOfficer
            {
                InvestigationId = dto.InvestigationId,
                PoliceOfficerId = dto.PoliceOfficerId,
                TeamRole = dto.TeamRole,
                AssignedDate = DateTime.Now
            };

            _context.InvestigationOfficers.Add(assignment);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetAssignment),
                new
                {
                    investigationId = assignment.InvestigationId,
                    policeOfficerId = assignment.PoliceOfficerId
                },
                new InvestigationOfficerDto
                {
                    InvestigationId = assignment.InvestigationId,
                    PoliceOfficerId = assignment.PoliceOfficerId,
                    TeamRole = assignment.TeamRole,
                    AssignedDate = assignment.AssignedDate
                });
        }

        // PUT: api/InvestigationOfficers/{investigationId}/{policeOfficerId}
        // Update the team role of an assigned officer.
        [HttpPut("{investigationId:int}/{policeOfficerId:int}")]
        public async Task<IActionResult> UpdateAssignment(
            int investigationId,
            int policeOfficerId,
            UpdateInvestigationOfficerDto dto)
        {
            var assignment = await _context.InvestigationOfficers
                .FirstOrDefaultAsync(io =>
                    io.InvestigationId == investigationId &&
                    io.PoliceOfficerId == policeOfficerId);

            if (assignment == null)
            {
                return NotFound();
            }

            if (!AllowedRoles.Contains(dto.TeamRole))
            {
                return BadRequest("Please select a valid team role.");
            }

            assignment.TeamRole = dto.TeamRole;

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // DELETE: api/InvestigationOfficers/{investigationId}/{policeOfficerId}
        // Remove an officer from an investigation team.
        [HttpDelete("{investigationId:int}/{policeOfficerId:int}")]
        public async Task<IActionResult> DeleteAssignment(
            int investigationId,
            int policeOfficerId)
        {
            var assignment = await _context.InvestigationOfficers
                .FirstOrDefaultAsync(io =>
                    io.InvestigationId == investigationId &&
                    io.PoliceOfficerId == policeOfficerId);

            if (assignment == null)
            {
                return NotFound();
            }

            _context.InvestigationOfficers.Remove(assignment);

            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}