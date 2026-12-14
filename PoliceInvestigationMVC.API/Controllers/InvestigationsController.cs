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
        public async Task<ActionResult<IEnumerable<InvestigationDto>>> GetInvestigations(
            [FromQuery] int? officerId)
        {
            IEnumerable<Investigation> investigations;

            // Administrators can view all active investigations.
            if (User.IsInRole("Administrator"))
            {
                investigations = await _investigationService
                    .GetForAdministratorAsync(officerId);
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

            // TEMPORARY DIAGNOSTIC: Check whether officer names are loaded.
            var diagnostic = investigations.Select(i => new
            {
                i.CaseNumber,
                i.InvestigatingOfficerId,
                OfficerName = i.InvestigatingOfficer?.Name
            }).ToList();

            // Return only the fields defined in the response DTO.
            var result = investigations.Select(i => new InvestigationDto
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
                InvestigatingOfficerId = i.InvestigatingOfficerId,
                InvestigatingOfficerName = i.InvestigatingOfficer?.Name
            });

            return Ok(result);
        }

        // GET: api/Investigations/CaseSummary
        // Return a summary of all investigations, including archived cases.
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpGet("CaseSummary")]
        public async Task<IActionResult> GetCaseSummary()
        {
            var investigations = await _context.Investigations
                .Select(i => new
                {
                    i.CaseNumber,
                    i.Title,
                    i.Status
                })
                .ToListAsync();

            return Ok(investigations);
        }

        // GET: api/Investigations/OpenCaseCount
        // Count investigations with Open status.
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpGet("OpenCaseCount")]
        public async Task<IActionResult> GetOpenCaseCount()
        {
            int count = await _context.Investigations
                .CountAsync(i => i.Status == "Open");

            return Ok(count);
        }

        // Checks whether any open investigations exist.
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpGet("HasOpenCases")]
        public async Task<IActionResult> HasOpenCases()
        {
            bool hasOpenCases = await _context.Investigations
                .AnyAsync(i => i.Status == "Open");

            return Ok(hasOpenCases);
        }

        // Checks whether all investigations have case numbers.
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpGet("CheckCaseNumbers")]
        public async Task<IActionResult> CheckCaseNumbers()
        {
            bool allHaveCaseNumbers = await _context.Investigations
                .AllAsync(i => !string.IsNullOrWhiteSpace(i.CaseNumber));

            return Ok(allHaveCaseNumbers);
        }

        // Calculates the average age of investigations in days.
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpGet("AverageCaseAge")]
        public async Task<IActionResult> GetAverageCaseAge()
        {
            var dates = await _context.Investigations
                .Select(i => i.DateCreated)
                .ToListAsync();

            if (dates.Count == 0)
            {
                return Ok(new
                {
                    HasInvestigations = false,
                    AverageDays = 0
                });
            }

            double averageDays = dates
                .Average(date => (DateTime.Now - date).TotalDays);

            return Ok(new
            {
                HasInvestigations = true,
                AverageDays = averageDays
            });
        }

        // GET: api/Investigations/FirstInvestigation
        // Retrieves the first investigation for the MVC Generics demonstration.
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpGet("FirstInvestigation")]
        public async Task<ActionResult<InvestigationDto>> GetFirstInvestigation()
        {
            var investigation = await _investigationService.GetAllAsync();

            var firstInvestigation = investigation.FirstOrDefault();

            if (firstInvestigation == null)
            {
                return NotFound();
            }

            var result = new InvestigationDto
            {
                Id = firstInvestigation.Id,
                CaseNumber = firstInvestigation.CaseNumber,
                Complainant = firstInvestigation.Complainant,
                CrimeCategory = firstInvestigation.CrimeCategory,
                Title = firstInvestigation.Title,
                Description = firstInvestigation.Description,
                Status = firstInvestigation.Status,
                IsReviewed = firstInvestigation.IsReviewed,
                CaseType = firstInvestigation.CaseType,
                Priority = firstInvestigation.Priority,
                DateCreated = firstInvestigation.DateCreated,
                InvestigatingOfficerId = firstInvestigation.InvestigatingOfficerId,
                InvestigatingOfficerName = firstInvestigation.InvestigatingOfficer?.Name
            };

            return Ok(result);
        }

        // Defines a delegate that checks investigation priority.
        private delegate bool InvestigationCheck(Investigation investigation);

        // Retrieves high-priority investigations.
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpGet("HighPriorityCases")]
        public async Task<IActionResult> GetHighPriorityCases()
        {
            InvestigationCheck isHighPriority =
                i => i.Priority == "High";

            var investigations = await _context.Investigations
                .ToListAsync();

            var highPriorityCases = investigations
                .Where(i => isHighPriority(i))
                .Select(i => new InvestigationDto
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
                    InvestigatingOfficerId = i.InvestigatingOfficerId,
                    InvestigatingOfficerName = i.InvestigatingOfficer?.Name
                })
                .ToList();

            return Ok(highPriorityCases);
        }

        // Retrieves closed investigations.
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpGet("ClosedCases")]
        public async Task<IActionResult> GetClosedCases()
        {
            var closedCases = await _context.Investigations
                .Where(i => i.Status == "Closed")
                .Select(i => new InvestigationDto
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
                    InvestigatingOfficerId = i.InvestigatingOfficerId,
                    InvestigatingOfficerName = i.InvestigatingOfficer!.Name
                })
                .ToListAsync();

            return Ok(closedCases);
        }

        // Groups investigations according to their status.
        [ApiExplorerSettings(IgnoreApi = true)]
            [HttpGet("CasesByStatus")]
            public async Task<IActionResult> GetCasesByStatus()
            {
                var cases = await _context.Investigations
                    .GroupBy(i => i.Status)
                    .Select(g => new
                    {
                        Status = g.Key,
                        Total = g.Count()
                    })
                    .ToListAsync();

                return Ok(cases);
            }

        // Retrieves the first investigation for the delegate demonstration.
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpGet("FirstInvestigationForDelegate")]
        public async Task<ActionResult<InvestigationDto>> GetFirstInvestigationForDelegate()
        {
            var investigation = await _investigationService.GetAllAsync();

            var firstInvestigation = investigation.FirstOrDefault();

            if (firstInvestigation == null)
            {
                return NotFound();
            }

            var result = new InvestigationDto
            {
                Id = firstInvestigation.Id,
                CaseNumber = firstInvestigation.CaseNumber,
                Complainant = firstInvestigation.Complainant,
                CrimeCategory = firstInvestigation.CrimeCategory,
                Title = firstInvestigation.Title,
                Description = firstInvestigation.Description,
                Status = firstInvestigation.Status,
                IsReviewed = firstInvestigation.IsReviewed,
                CaseType = firstInvestigation.CaseType,
                Priority = firstInvestigation.Priority,
                DateCreated = firstInvestigation.DateCreated,
                InvestigatingOfficerId = firstInvestigation.InvestigatingOfficerId,
                InvestigatingOfficerName = firstInvestigation.InvestigatingOfficer?.Name
            };

            return Ok(result);
        }

        // GET: api/Investigations/archived
        // Only Administrators can view archived investigations.
        [HttpGet("archived")]
        [Authorize(Roles = "Administrator")]
        public async Task<ActionResult<IEnumerable<InvestigationDto>>> GetArchivedInvestigations()
        {
            try
            {
                var investigations = await _investigationService.GetArchivedAsync();

                var result = investigations.Select(i => new InvestigationDto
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
                    InvestigatingOfficerId = i.InvestigatingOfficerId,
                    InvestigatingOfficerName = i.InvestigatingOfficer?.Name
                });

                return Ok(result);
            }
            catch (Exception ex)
            {
                // Handle unexpected errors.
                return BadRequest(new { message = ex.Message });
            }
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
                Complainant = investigation.Complainant,
                CrimeCategory = investigation.CrimeCategory,
                Title = investigation.Title,
                Description = investigation.Description,
                Status = investigation.Status,
                IsReviewed = investigation.IsReviewed,
                CaseType = investigation.CaseType,
                Priority = investigation.Priority,
                DateCreated = investigation.DateCreated,
                InvestigatingOfficerId = investigation.InvestigatingOfficerId,
                InvestigatingOfficerName = investigation.InvestigatingOfficer?.Name,

                // Return the IDs of officers assigned to the investigation.
                TeamOfficerIds = await _context.InvestigationOfficers
                    .Where(io => io.InvestigationId == investigation.Id)
                    .Select(io => io.PoliceOfficerId)
                    .ToListAsync(),

                // Return detailed information about each assigned team member.
                InvestigationOfficers = await _context.InvestigationOfficers
                    .Where(io => io.InvestigationId == investigation.Id)
                    .Select(io => new InvestigationTeamMemberDto
                    {
                        PoliceOfficerName = io.PoliceOfficer != null
                            ? io.PoliceOfficer.Name
                            : "Officer not found",

                        TeamRole = io.TeamRole,
                        AssignedDate = io.AssignedDate
                    })
                    .ToListAsync()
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
                Complainant = dto.Complainant,
                CrimeCategory = dto.CrimeCategory,
                Title = dto.Title,
                Description = dto.Description,
                Status = dto.Status,
                IsReviewed = false,
                CaseType = dto.CaseType,
                Priority = dto.Priority,
                DateCreated = DateTime.Now,
                InvestigatingOfficerId = dto.InvestigatingOfficerId
            };

            investigation = await _investigationService.CreateWithTeamAsync(
                investigation,
                dto.TeamOfficerIds);

            // Prepare the response using the investigation DTO.
            var result = new InvestigationDto
            {
                Id = investigation.Id,
                CaseNumber = investigation.CaseNumber,
                Complainant = investigation.Complainant,
                CrimeCategory = investigation.CrimeCategory,
                Title = investigation.Title,
                Description = investigation.Description,
                Status = investigation.Status,
                IsReviewed = investigation.IsReviewed,
                CaseType = investigation.CaseType,
                Priority = investigation.Priority,
                DateCreated = investigation.DateCreated,
                InvestigatingOfficerId = investigation.InvestigatingOfficerId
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
            if (id <= 0)
            {
                return BadRequest("Invalid investigation ID.");
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var investigation = await _investigationService.GetByIdAsync(id);

            if (investigation == null)
            {
                return NotFound(new
                {
                    message = $"Investigation with ID {id} was not found."
                });
            }

            bool isAdministrator = User.IsInRole("Administrator");
            bool isPoliceOfficer = User.IsInRole("PoliceOfficer");

            if (!isAdministrator && !isPoliceOfficer)
            {
                return Forbid();
            }

            if (isPoliceOfficer)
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

                if (!isAssigned)
                {
                    return NotFound();
                }

                if (dto.InvestigatingOfficerId.HasValue &&
                    dto.InvestigatingOfficerId != investigation.InvestigatingOfficerId)
                {
                    return Forbid();
                }

                // Police Officers cannot change administrative fields.
                dto.IsReviewed = investigation.IsReviewed;
                dto.TeamOfficerIds = new List<int>();
            }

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

            bool caseNumberExists = await _context.Investigations
                .AnyAsync(i => i.CaseNumber == dto.CaseNumber && i.Id != id);

            if (caseNumberExists)
            {
                return BadRequest("This case number is already in use.");
            }

            // Map the DTO to the existing investigation.
            investigation.CaseNumber = dto.CaseNumber;
            investigation.Complainant = dto.Complainant;
            investigation.CrimeCategory = dto.CrimeCategory;
            investigation.Title = dto.Title;
            investigation.Description = dto.Description;
            investigation.Status = dto.Status;
            investigation.CaseType = dto.CaseType;
            investigation.Priority = dto.Priority;

            if (isAdministrator)
            {
                investigation.InvestigatingOfficerId =
                    dto.InvestigatingOfficerId;

                investigation.IsReviewed = dto.IsReviewed;
            }

            // Administrators can update team assignments.
            // Police Officers retain their existing assignments.
            var teamOfficerIds = isAdministrator
                ? dto.TeamOfficerIds.ToArray()
                : Array.Empty<int>();

            // Validate that all selected team officers exist.
            if (isAdministrator)
            {
                var selectedTeamIds = teamOfficerIds
                    .Distinct()
                    .Where(officerId =>
                        officerId != dto.InvestigatingOfficerId)
                    .ToArray();

                int validOfficerCount = await _context.PoliceOfficers
                    .CountAsync(o => selectedTeamIds.Contains(o.Id));

                if (validOfficerCount != selectedTeamIds.Length)
                {
                    return BadRequest(
                        "One or more selected team members are invalid.");
                }

                teamOfficerIds = selectedTeamIds;
            }

            bool updated = await _investigationService
                .UpdateInvestigationWithTeamAsync(
                    investigation,
                    teamOfficerIds,
                    isAdministrator);

            if (!updated)
            {
                return NotFound();
            }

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

        // GET: api/Investigations/officers
        // Retrieve active police officers for dropdowns and assignments.
        [HttpGet("officers")]
        public async Task<ActionResult<IEnumerable<PoliceOfficerDto>>> GetPoliceOfficers()
        {
            var officers = await _investigationService.GetAllPoliceOfficersAsync();

            var result = officers.Select(o => new PoliceOfficerDto
            {
                Id = o.Id,
                Name = o.Name,
                ServiceNumber = o.ServiceNumber,
                Rank = o.Rank,
                EmploymentStatus = o.EmploymentStatus
            });

            return Ok(result);
        }
    }
}