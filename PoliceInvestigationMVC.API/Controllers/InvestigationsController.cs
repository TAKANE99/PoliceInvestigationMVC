using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using PoliceInvestigationMVC.Data;
using PoliceInvestigationMVC.Models;
using PoliceInvestigationMVC.Services.Interfaces;
using PoliceInvestigationMVC.API.DTOs;

namespace PoliceInvestigationMVC.API.Controllers
{
    // Only Administrators and Police Officers can access this controller.
    [Authorize(Roles = "Administrator,PoliceOfficer")]
    [ApiController]
    [Route("api/[controller]")]
    public class InvestigationsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IInvestigationService _investigationService;

        // Inject the database context and investigation service.
        public InvestigationsController(
            ApplicationDbContext context,
            IInvestigationService investigationService)
        {
            _context = context;
            _investigationService = investigationService;
        }

        // GET: api/Investigations
        // Return all investigations the current user is allowed to view.
        [HttpGet]
        public async Task<ActionResult<IEnumerable<InvestigationDto>>> GetInvestigations()
        {
            IEnumerable<Investigation> investigations;

            // Administrators can view all active investigations.
            if (User.IsInRole("Administrator"))
            {
                investigations = await _investigationService
                    .GetForAdministratorAsync(null);
            }
            // Police Officers can view only their assigned investigations.
            else if (User.IsInRole("PoliceOfficer"))
            {
                // Get the logged-in user's Identity ID from the JWT.
                var userId = User.FindFirst(
                    System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

                // Find the PoliceOfficer record linked to this user account.
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized();
                }

                var officer = await _context.PoliceOfficers
                    .FirstOrDefaultAsync(o => o.ApplicationUserId == userId);

                if (officer == null)
                {
                    return Forbid();
                }

                investigations = await _investigationService
                    .GetForOfficerAsync(officer.Id);
            }
            else
            {
                return Forbid();
            }

            // Return only the fields defined in the response DTO.
            var result = investigations.Select(i => new InvestigationDto
            {
                Id = i.Id,
                CaseNumber = i.CaseNumber,
                Title = i.Title,
                Status = i.Status,
                CaseType = i.CaseType,
                Priority = i.Priority,
                DateCreated = i.DateCreated
            });

            return Ok(result);
        }

        // GET: api/Investigations/{id}
        // Retrieve one investigation if the user has permission to view it.
        [HttpGet("{id}")]
        public async Task<ActionResult<InvestigationDto>> GetInvestigation(int id)
        {
            var investigation = await _investigationService.GetByIdAsync(id);

            if (investigation == null)
            {
                return NotFound(new
                {
                    message = $"Investigation with ID {id} was not found."
                });
            }

            // Administrators can view any active investigation.
            if (User.IsInRole("Administrator"))
            {
                // Continue below to return the investigation.
            }
            else if (User.IsInRole("PoliceOfficer"))
            {
                var userId = User.FindFirst(
                    System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized();
                }

                var officer = await _context.PoliceOfficers
                    .FirstOrDefaultAsync(o => o.ApplicationUserId == userId);

                if (officer == null)
                {
                    return Forbid();
                }

                // Check whether the officer is the lead or a team member.
                var assignedInvestigations = await _investigationService
                    .GetForOfficerAsync(officer.Id);

                bool isAssigned = assignedInvestigations
                    .Any(i => i.Id == investigation.Id);

                // Hide cases that are not assigned to this officer.
                if (!isAssigned)
                {
                    return NotFound(new
                    {
                        message = $"Investigation with ID {id} was not found."
                    });
                }
            }
            else
            {
                return Forbid();
            }

            // Map the entity to a DTO before returning it to the client.
            var result = new InvestigationDto
            {
                Id = investigation.Id,
                CaseNumber = investigation.CaseNumber,
                Title = investigation.Title,
                Status = investigation.Status,
                CaseType = investigation.CaseType,
                Priority = investigation.Priority,
                DateCreated = investigation.DateCreated
            };

            return Ok(result);
        }

        // POST: api/Investigations
        // Create a new investigation.
        [HttpPost]
        public async Task<ActionResult<InvestigationDto>> CreateInvestigation(
            CreateInvestigationDto dto)
        {
            // Ensure the selected lead officer exists.
            if (dto.InvestigatingOfficerId.HasValue)
            {
                bool officerExists = await _context.PoliceOfficers
                    .AnyAsync(o => o.Id == dto.InvestigatingOfficerId.Value);

                if (!officerExists)
                {
                    return BadRequest("The selected police officer does not exist.");
                }
            }

            // Convert the incoming DTO into an investigation entity.
            var investigation = new Investigation
            {
                CaseNumber = dto.CaseNumber,
                Title = dto.Title,
                Description = dto.Description,
                Status = dto.Status,
                CaseType = dto.CaseType,
                Priority = dto.Priority,
                DateCreated = DateTime.Now,
                InvestigatingOfficerId = dto.InvestigatingOfficerId
            };

            investigation = await _investigationService.CreateAsync(investigation);

            // Prepare the response using the investigation DTO.
            var result = new InvestigationDto
            {
                Id = investigation.Id,
                CaseNumber = investigation.CaseNumber,
                Title = investigation.Title,
                Status = investigation.Status,
                CaseType = investigation.CaseType,
                Priority = investigation.Priority,
                DateCreated = investigation.DateCreated
            };

            // Return 201 Created with a link to the new investigation.
            return CreatedAtAction(
                nameof(GetInvestigation),
                new { id = investigation.Id },
                result);
        }

        // PUT: api/Investigations/{id}
        // Update an existing investigation.
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateInvestigation(
            int id, UpdateInvestigationDto dto)
        {
            var investigation = await _investigationService
                .GetByIdAsync(id);

            if (investigation == null)
            {
                return NotFound(new
                {
                    message = $"Investigation with ID {id} was not found."
                });
            }

            bool isAdministrator = User.IsInRole("Administrator");
            bool isPoliceOfficer = User.IsInRole("PoliceOfficer");

            if (isAdministrator)
            {
                // Administrator may update any active investigation.
            }
            else if (isPoliceOfficer)
            {
                var userId = User.FindFirst(
                    System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized();
                }

                var officer = await _context.PoliceOfficers
                    .FirstOrDefaultAsync(o => o.ApplicationUserId == userId);

                if (officer == null)
                {
                    return Forbid();
                }

                var assignedInvestigations = await _investigationService
                    .GetForOfficerAsync(officer.Id);

                bool isAssigned = assignedInvestigations
                    .Any(i => i.Id == investigation.Id);

                // Officers may update only investigations assigned to them.
                if (!isAssigned)
                {
                    return NotFound(new
                    {
                        message = $"Investigation with ID {id} was not found."
                    });
                }

                // Police Officers cannot change the lead officer.
                if (dto.InvestigatingOfficerId.HasValue &&
                    dto.InvestigatingOfficerId != investigation.InvestigatingOfficerId)
                {
                    return Forbid();
                }
            }
            else
            {
                return Forbid();
            }

            // Only Administrators can change the lead officer.
            if (isAdministrator && dto.InvestigatingOfficerId.HasValue)
            {
                bool officerExists = await _context.PoliceOfficers
                    .AnyAsync(o => o.Id == dto.InvestigatingOfficerId.Value);

                if (!officerExists)
                {
                    return BadRequest(
                        "The selected police officer does not exist.");
                }
            }

            // Check for duplicate case numbers.
            bool caseNumberExists = await _context.Investigations
                .AnyAsync(i => i.CaseNumber == dto.CaseNumber && i.Id != id);

            if (caseNumberExists)
            {
                return BadRequest(
                    "This case number is already in use.");
            }

            // Update the investigation details.
            investigation.CaseNumber = dto.CaseNumber;
            investigation.Title = dto.Title;
            investigation.Description = dto.Description;
            investigation.Status = dto.Status;
            investigation.CaseType = dto.CaseType;
            investigation.Priority = dto.Priority;

            // Keep the current lead officer for Police Officers.
            if (isAdministrator)
            {
                investigation.InvestigatingOfficerId =
                    dto.InvestigatingOfficerId;
            }

            bool updated = await _investigationService
                .UpdateAsync(investigation);

            if (!updated)
            {
                return NotFound(new
                {
                    message = $"Investigation with ID {id} was not found."
                });
            }

            // 204 means the update succeeded with no response body.
            return NoContent();
        }

        // Soft-delete an investigation.
        // Only Administrators are allowed to perform this action.
        [Authorize(Roles = "Administrator")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> SoftDeleteInvestigation(int id)
        {
            bool deleted = await _investigationService
                .SoftDeleteAsync(id);

            if (!deleted)
            {
                return NotFound(new
                {
                    message = $"Investigation with ID {id} was not found."
                });
            }

            return Ok(new
            {
                message = "Investigation successfully soft-deleted.",
                investigationId = id
            });
        }

        // POST: api/Investigations/31/restore
        // Only Administrators can restore soft-deleted investigations.
        [HttpPost("{id}/restore")]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> RestoreInvestigation(int id)
        {
            bool restored = await _investigationService
                .RestoreAsync(id);

            if (!restored)
            {
                return NotFound(new
                {
                    message = $"Investigation with ID {id} was not found, or it is already active."
                });
            }

            return Ok(new
            {
                message = "Investigation successfully restored.",
                investigationId = id
            });
        }
    }
}