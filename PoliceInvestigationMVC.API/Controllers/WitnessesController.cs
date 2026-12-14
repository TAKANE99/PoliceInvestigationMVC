using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoliceInvestigationMVC.API.DTOs;
using PoliceInvestigationMVC.Data;
using PoliceInvestigationMVC.Models;
using System.Security.Claims;

namespace PoliceInvestigationMVC.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Administrator,PoliceOfficer")]
    public class WitnessesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public WitnessesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Identify the Police Officer linked to the logged-in account.
        private async Task<PoliceOfficer?> GetLoggedInOfficerAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return null;

            return await _context.PoliceOfficers
                .FirstOrDefaultAsync(o => o.ApplicationUserId == userId);
        }

        // Check whether an investigation belongs to the logged-in officer.
        private async Task<bool> IsAssignedInvestigationAsync(int investigationId)
        {
            var officer = await GetLoggedInOfficerAsync();

            if (officer == null)
                return false;

            return await _context.Investigations.AnyAsync(i =>
                i.Id == investigationId &&
                i.InvestigatingOfficerId == officer.Id);
        }

        // Officers can only access witnesses linked to their own investigations.
        private IQueryable<Witness> GetAccessibleWitnesses()
        {
            var query = _context.Witnesses
                .Include(w => w.Investigation)
                .AsQueryable();

            if (User.IsInRole("Administrator"))
                return query;

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            return query.Where(w =>
                w.Investigation != null &&
                w.Investigation.InvestigatingOfficer != null &&
                w.Investigation.InvestigatingOfficer.ApplicationUserId == userId);
        }

        // Convert the database entity into the response DTO.
        private static WitnessDto MapWitness(Witness witness)
        {
            return new WitnessDto
            {
                Id = witness.Id,
                Name = witness.Name,
                ContactInformation = witness.ContactInformation,
                Statement = witness.Statement,
                StatementDate = witness.StatementDate,
                InvestigationId = witness.InvestigationId,
                CaseNumber = witness.Investigation?.CaseNumber
            };
        }

        // GET: api/Witnesses
        // Administrators see all witnesses.
        // Officers see witnesses linked to their investigations.
        [HttpGet]
        public async Task<ActionResult<IEnumerable<WitnessDto>>> GetWitnesses(
            [FromQuery] string? searchString)
        {
            var witnesses = GetAccessibleWitnesses();

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                witnesses = witnesses.Where(w =>
                    w.Name.Contains(searchString) ||
                    w.ContactInformation.Contains(searchString) ||
                    (w.Investigation != null &&
                     w.Investigation.CaseNumber.Contains(searchString)));
            }

            var result = await witnesses
                .OrderBy(w => w.Name)
                .Select(w => new WitnessDto
                {
                    Id = w.Id,
                    Name = w.Name,
                    ContactInformation = w.ContactInformation,
                    Statement = w.Statement,
                    StatementDate = w.StatementDate,
                    InvestigationId = w.InvestigationId,
                    CaseNumber = w.Investigation != null
                        ? w.Investigation.CaseNumber
                        : null
                })
                .ToListAsync();

            return Ok(result);
        }

        // GET: api/Witnesses/{id}
        // Retrieve one witness record.
        [HttpGet("{id:int}")]
        public async Task<ActionResult<WitnessDto>> GetWitness(int id)
        {
            var witness = await GetAccessibleWitnesses()
                .FirstOrDefaultAsync(w => w.Id == id);

            if (witness == null)
                return NotFound(new { message = "Witness record not found." });

            return Ok(MapWitness(witness));
        }

        // GET: api/Witnesses/by-investigation/{investigationId}
        // Retrieve witnesses linked to one investigation.
        [HttpGet("by-investigation/{investigationId:int}")]
        public async Task<ActionResult<IEnumerable<WitnessDto>>> GetWitnessesByInvestigation(
            int investigationId)
        {
            var investigation = await _context.Investigations
                .FirstOrDefaultAsync(i => i.Id == investigationId);

            if (investigation == null)
                return NotFound(new { message = "Investigation not found." });

            if (User.IsInRole("PoliceOfficer") &&
                !await IsAssignedInvestigationAsync(investigationId))
            {
                return Forbid();
            }

            var witnesses = await _context.Witnesses
                .Include(w => w.Investigation)
                .Where(w => w.InvestigationId == investigationId)
                .OrderBy(w => w.Name)
                .ToListAsync();

            return Ok(witnesses.Select(MapWitness));
        }

        // GET: api/Witnesses/investigations/dropdown
        // Return investigations available to the logged-in user.
        [HttpGet("investigations/dropdown")]
        public async Task<IActionResult> GetInvestigationDropdown()
        {
            var investigations = _context.Investigations.AsQueryable();

            if (User.IsInRole("PoliceOfficer"))
            {
                var officer = await GetLoggedInOfficerAsync();

                if (officer == null)
                    return Forbid();

                investigations = investigations.Where(i =>
                    i.InvestigatingOfficerId == officer.Id);
            }

            var result = await investigations
                .OrderBy(i => i.CaseNumber)
                .Select(i => new
                {
                    i.Id,
                    i.CaseNumber
                })
                .ToListAsync();

            return Ok(result);
        }

        // POST: api/Witnesses
        // Register a new witness.
        [Authorize(Roles = "PoliceOfficer")]
        [HttpPost]
        public async Task<ActionResult<WitnessDto>> CreateWitness(
            [FromBody] CreateWitnessDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var assigned = await IsAssignedInvestigationAsync(dto.InvestigationId);

            if (!assigned)
                return Forbid();

            var investigationExists = await _context.Investigations
                .AnyAsync(i => i.Id == dto.InvestigationId);

            if (!investigationExists)
                return BadRequest(new { message = "Selected investigation does not exist." });

            var witness = new Witness
            {
                Name = dto.Name,
                ContactInformation = dto.ContactInformation,
                Statement = dto.Statement,
                StatementDate = DateTime.Today,
                InvestigationId = dto.InvestigationId
            };

            _context.Witnesses.Add(witness);
            await _context.SaveChangesAsync();

            await _context.Entry(witness)
                .Reference(w => w.Investigation)
                .LoadAsync();

            var result = MapWitness(witness);

            return CreatedAtAction(
                nameof(GetWitness),
                new { id = witness.Id },
                result);
        }

        // PUT: api/Witnesses/{id}
        // Update an existing witness record.
        [Authorize(Roles = "PoliceOfficer")]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateWitness(
            int id,
            [FromBody] UpdateWitnessDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var witness = await _context.Witnesses
                .Include(w => w.Investigation)
                .FirstOrDefaultAsync(w => w.Id == id);

            if (witness == null)
                return NotFound(new { message = "Witness record not found." });

            if (!await IsAssignedInvestigationAsync(witness.InvestigationId))
                return Forbid();

            // Keep the original investigation relationship.
            witness.Name = dto.Name;
            witness.ContactInformation = dto.ContactInformation;
            witness.Statement = dto.Statement;
            witness.StatementDate = dto.StatementDate;

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // DELETE: api/Witnesses/{id}
        // Witness deletion is prohibited to preserve investigation records.
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteWitness(int id)
        {
            var witness = await GetAccessibleWitnesses()
                .FirstOrDefaultAsync(w => w.Id == id);

            if (witness == null)
                return NotFound(new { message = "Witness record not found." });

            return Conflict(new
            {
                message = "Deletion is not permitted. Witness records must be retained for investigation purposes."
            });
        }
    }
}