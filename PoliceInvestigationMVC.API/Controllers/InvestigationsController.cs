using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using PoliceInvestigationMVC.Data;
using PoliceInvestigationMVC.Models;
using PoliceInvestigationMVC.Services.Interfaces;
using PoliceInvestigationMVC.API.DTOs;
using System.Security.Claims;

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

            // Station Administrators can view investigations
            // belonging only to their own police station.
            if (User.IsInRole("Administrator"))
            {
                var userId = User.FindFirst(
                    System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized();
                }

                var stationId = await _context.Users
                    .Where(u => u.Id == userId)
                    .Select(u => u.StationId)
                    .FirstOrDefaultAsync();

                if (!stationId.HasValue)
                {
                    return Forbid();
                }

                investigations = await _context.Investigations
                    .Where(i => i.StationId == stationId.Value && !i.IsDeleted)
                    .Include(i => i.InvestigatingOfficer)
                    .OrderByDescending(i => i.DateCreated)
                    .ToListAsync();

                // If an officer filter was supplied, apply it within this station.
                if (officerId.HasValue)
                {
                    investigations = investigations
                        .Where(i => i.InvestigatingOfficerId == officerId.Value)
                        .ToList();
                }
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
        // Return summaries of investigations the current user may access.
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpGet("CaseSummary")]
        public async Task<IActionResult> GetCaseSummary()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized();
            }

            var query = _context.Investigations.AsNoTracking();

            if (User.IsInRole("Administrator"))
            {
                var stationId = await _context.Users
                    .Where(u => u.Id == userId)
                    .Select(u => u.StationId)
                    .FirstOrDefaultAsync();

                if (!stationId.HasValue)
                {
                    return Forbid();
                }

                query = query.Where(i => i.StationId == stationId.Value);
            }
            else if (User.IsInRole("PoliceOfficer"))
            {
                var officerId = await _context.PoliceOfficers
                    .Where(o => o.ApplicationUserId == userId)
                    .Select(o => (int?)o.Id)
                    .FirstOrDefaultAsync();

                if (!officerId.HasValue)
                {
                    return Forbid();
                }

                query = query.Where(i =>
                    i.InvestigatingOfficerId == officerId.Value ||
                    _context.InvestigationOfficers.Any(io =>
                        io.InvestigationId == i.Id &&
                        io.PoliceOfficerId == officerId.Value));
            }
            else
            {
                return Forbid();
            }

            var investigations = await query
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
        // Count open investigations the current user is authorised to access.
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpGet("OpenCaseCount")]
        public async Task<IActionResult> GetOpenCaseCount()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized();
            }

            var query = _context.Investigations.AsNoTracking();

            if (User.IsInRole("Administrator"))
            {
                var stationId = await _context.Users
                    .Where(u => u.Id == userId)
                    .Select(u => u.StationId)
                    .FirstOrDefaultAsync();

                if (!stationId.HasValue)
                {
                    return Forbid();
                }

                query = query.Where(i => i.StationId == stationId.Value);
            }
            else if (User.IsInRole("PoliceOfficer"))
            {
                var officerId = await _context.PoliceOfficers
                    .Where(o => o.ApplicationUserId == userId)
                    .Select(o => (int?)o.Id)
                    .FirstOrDefaultAsync();

                if (!officerId.HasValue)
                {
                    return Forbid();
                }

                query = query.Where(i =>
                    i.InvestigatingOfficerId == officerId.Value ||
                    _context.InvestigationOfficers.Any(io =>
                        io.InvestigationId == i.Id &&
                        io.PoliceOfficerId == officerId.Value));
            }
            else
            {
                return Forbid();
            }

            int count = await query.CountAsync(i => i.Status == "Open");

            return Ok(count);
        }

        // Checks whether any open investigations exist that the current user may access.
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpGet("HasOpenCases")]
        public async Task<IActionResult> HasOpenCases()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized();
            }

            var query = _context.Investigations.AsNoTracking();

            if (User.IsInRole("Administrator"))
            {
                var stationId = await _context.Users
                    .Where(u => u.Id == userId)
                    .Select(u => u.StationId)
                    .FirstOrDefaultAsync();

                if (!stationId.HasValue)
                {
                    return Forbid();
                }

                query = query.Where(i => i.StationId == stationId.Value);
            }
            else if (User.IsInRole("PoliceOfficer"))
            {
                var officerId = await _context.PoliceOfficers
                    .Where(o => o.ApplicationUserId == userId)
                    .Select(o => (int?)o.Id)
                    .FirstOrDefaultAsync();

                if (!officerId.HasValue)
                {
                    return Forbid();
                }

                query = query.Where(i =>
                    i.InvestigatingOfficerId == officerId.Value ||
                    _context.InvestigationOfficers.Any(io =>
                        io.InvestigationId == i.Id &&
                        io.PoliceOfficerId == officerId.Value));
            }
            else
            {
                return Forbid();
            }

            bool hasOpenCases = await query
                .AnyAsync(i => i.Status == "Open");

            return Ok(hasOpenCases);
        }

        // Checks whether all investigations accessible to the current user have case numbers.
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpGet("CheckCaseNumbers")]
        public async Task<IActionResult> CheckCaseNumbers()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized();
            }

            var query = _context.Investigations.AsNoTracking();

            if (User.IsInRole("Administrator"))
            {
                var stationId = await _context.Users
                    .Where(u => u.Id == userId)
                    .Select(u => u.StationId)
                    .FirstOrDefaultAsync();

                if (!stationId.HasValue)
                {
                    return Forbid();
                }

                query = query.Where(i => i.StationId == stationId.Value);
            }
            else if (User.IsInRole("PoliceOfficer"))
            {
                var officerId = await _context.PoliceOfficers
                    .Where(o => o.ApplicationUserId == userId)
                    .Select(o => (int?)o.Id)
                    .FirstOrDefaultAsync();

                if (!officerId.HasValue)
                {
                    return Forbid();
                }

                query = query.Where(i =>
                    i.InvestigatingOfficerId == officerId.Value ||
                    _context.InvestigationOfficers.Any(io =>
                        io.InvestigationId == i.Id &&
                        io.PoliceOfficerId == officerId.Value));
            }
            else
            {
                return Forbid();
            }

            bool allHaveCaseNumbers = await query
                .AllAsync(i => !string.IsNullOrWhiteSpace(i.CaseNumber));

            return Ok(allHaveCaseNumbers);
        }

        // Calculates the average age of investigations in days for the current user's authorised cases.
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpGet("AverageCaseAge")]
        public async Task<IActionResult> GetAverageCaseAge()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized();
            }

            var query = _context.Investigations.AsNoTracking();

            if (User.IsInRole("Administrator"))
            {
                var stationId = await _context.Users
                    .Where(u => u.Id == userId)
                    .Select(u => u.StationId)
                    .FirstOrDefaultAsync();

                if (!stationId.HasValue)
                {
                    return Forbid();
                }

                query = query.Where(i => i.StationId == stationId.Value);
            }
            else if (User.IsInRole("PoliceOfficer"))
            {
                var officerId = await _context.PoliceOfficers
                    .Where(o => o.ApplicationUserId == userId)
                    .Select(o => (int?)o.Id)
                    .FirstOrDefaultAsync();

                if (!officerId.HasValue)
                {
                    return Forbid();
                }

                query = query.Where(i =>
                    i.InvestigatingOfficerId == officerId.Value ||
                    _context.InvestigationOfficers.Any(io =>
                        io.InvestigationId == i.Id &&
                        io.PoliceOfficerId == officerId.Value));
            }
            else
            {
                return Forbid();
            }

            var dates = await query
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
        // Retrieves the first investigation accessible to the current user for the MVC Generics demonstration.
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpGet("FirstInvestigation")]
        public async Task<ActionResult<InvestigationDto>> GetFirstInvestigation()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized();
            }

            var query = _context.Investigations
                .AsNoTracking()
                .Include(i => i.InvestigatingOfficer)
                .AsQueryable();

            if (User.IsInRole("Administrator"))
            {
                var stationId = await _context.Users
                    .Where(u => u.Id == userId)
                    .Select(u => u.StationId)
                    .FirstOrDefaultAsync();

                if (!stationId.HasValue)
                {
                    return Forbid();
                }

                query = query.Where(i => i.StationId == stationId.Value);
            }
            else if (User.IsInRole("PoliceOfficer"))
            {
                var officerId = await _context.PoliceOfficers
                    .Where(o => o.ApplicationUserId == userId)
                    .Select(o => (int?)o.Id)
                    .FirstOrDefaultAsync();

                if (!officerId.HasValue)
                {
                    return Forbid();
                }

                query = query.Where(i =>
                    i.InvestigatingOfficerId == officerId.Value ||
                    _context.InvestigationOfficers.Any(io =>
                        io.InvestigationId == i.Id &&
                        io.PoliceOfficerId == officerId.Value));
            }
            else
            {
                return Forbid();
            }

            var firstInvestigation = await query
                .OrderBy(i => i.Id)
                .FirstOrDefaultAsync();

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

        // Retrieves high-priority investigations accessible to the current user.
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpGet("HighPriorityCases")]
        public async Task<IActionResult> GetHighPriorityCases()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized();
            }

            var query = _context.Investigations.AsNoTracking();

            if (User.IsInRole("Administrator"))
            {
                var stationId = await _context.Users
                    .Where(u => u.Id == userId)
                    .Select(u => u.StationId)
                    .FirstOrDefaultAsync();

                if (!stationId.HasValue)
                {
                    return Forbid();
                }

                query = query.Where(i => i.StationId == stationId.Value);
            }
            else if (User.IsInRole("PoliceOfficer"))
            {
                var officerId = await _context.PoliceOfficers
                    .Where(o => o.ApplicationUserId == userId)
                    .Select(o => (int?)o.Id)
                    .FirstOrDefaultAsync();

                if (!officerId.HasValue)
                {
                    return Forbid();
                }

                query = query.Where(i =>
                    i.InvestigatingOfficerId == officerId.Value ||
                    _context.InvestigationOfficers.Any(io =>
                        io.InvestigationId == i.Id &&
                        io.PoliceOfficerId == officerId.Value));
            }
            else
            {
                return Forbid();
            }

            InvestigationCheck isHighPriority =
                i => i.Priority == "High";

            var investigations = await query
                .Include(i => i.InvestigatingOfficer)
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

        // Retrieves closed investigations accessible to the current user.
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpGet("ClosedCases")]
        public async Task<IActionResult> GetClosedCases()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized();
            }

            var query = _context.Investigations.AsNoTracking();

            if (User.IsInRole("Administrator"))
            {
                var stationId = await _context.Users
                    .Where(u => u.Id == userId)
                    .Select(u => u.StationId)
                    .FirstOrDefaultAsync();

                if (!stationId.HasValue)
                {
                    return Forbid();
                }

                query = query.Where(i => i.StationId == stationId.Value);
            }
            else if (User.IsInRole("PoliceOfficer"))
            {
                var officerId = await _context.PoliceOfficers
                    .Where(o => o.ApplicationUserId == userId)
                    .Select(o => (int?)o.Id)
                    .FirstOrDefaultAsync();

                if (!officerId.HasValue)
                {
                    return Forbid();
                }

                query = query.Where(i =>
                    i.InvestigatingOfficerId == officerId.Value ||
                    _context.InvestigationOfficers.Any(io =>
                        io.InvestigationId == i.Id &&
                        io.PoliceOfficerId == officerId.Value));
            }
            else
            {
                return Forbid();
            }

            var closedCases = await query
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
                    InvestigatingOfficerName = i.InvestigatingOfficer != null
                        ? i.InvestigatingOfficer.Name
                        : null
                })
                .ToListAsync();

            return Ok(closedCases);
        }

        // Groups investigations according to their status for the current user's authorised cases.
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpGet("CasesByStatus")]
        public async Task<IActionResult> GetCasesByStatus()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized();
            }

            var query = _context.Investigations.AsNoTracking();

            if (User.IsInRole("Administrator"))
            {
                var stationId = await _context.Users
                    .Where(u => u.Id == userId)
                    .Select(u => u.StationId)
                    .FirstOrDefaultAsync();

                if (!stationId.HasValue)
                {
                    return Forbid();
                }

                query = query.Where(i => i.StationId == stationId.Value);
            }
            else if (User.IsInRole("PoliceOfficer"))
            {
                var officerId = await _context.PoliceOfficers
                    .Where(o => o.ApplicationUserId == userId)
                    .Select(o => (int?)o.Id)
                    .FirstOrDefaultAsync();

                if (!officerId.HasValue)
                {
                    return Forbid();
                }

                query = query.Where(i =>
                    i.InvestigatingOfficerId == officerId.Value ||
                    _context.InvestigationOfficers.Any(io =>
                        io.InvestigationId == i.Id &&
                        io.PoliceOfficerId == officerId.Value));
            }
            else
            {
                return Forbid();
            }

            var cases = await query
                .GroupBy(i => i.Status)
                .Select(g => new
                {
                    Status = g.Key,
                    Total = g.Count()
                })
                .ToListAsync();

            return Ok(cases);
        }

        // Retrieves the first investigation accessible to the current user for the delegate demonstration.
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpGet("FirstInvestigationForDelegate")]
        public async Task<ActionResult<InvestigationDto>> GetFirstInvestigationForDelegate()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized();
            }

            var query = _context.Investigations
                .AsNoTracking()
                .Include(i => i.InvestigatingOfficer)
                .AsQueryable();

            if (User.IsInRole("Administrator"))
            {
                var stationId = await _context.Users
                    .Where(u => u.Id == userId)
                    .Select(u => u.StationId)
                    .FirstOrDefaultAsync();

                if (!stationId.HasValue)
                {
                    return Forbid();
                }

                query = query.Where(i => i.StationId == stationId.Value);
            }
            else if (User.IsInRole("PoliceOfficer"))
            {
                var officerId = await _context.PoliceOfficers
                    .Where(o => o.ApplicationUserId == userId)
                    .Select(o => (int?)o.Id)
                    .FirstOrDefaultAsync();

                if (!officerId.HasValue)
                {
                    return Forbid();
                }

                query = query.Where(i =>
                    i.InvestigatingOfficerId == officerId.Value ||
                    _context.InvestigationOfficers.Any(io =>
                        io.InvestigationId == i.Id &&
                        io.PoliceOfficerId == officerId.Value));
            }
            else
            {
                return Forbid();
            }

            var firstInvestigation = await query
                .OrderBy(i => i.Id)
                .FirstOrDefaultAsync();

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
        // Only Administrators can view archived investigations belonging to their station.
        [HttpGet("archived")]
        [Authorize(Roles = "Administrator")]
        public async Task<ActionResult<IEnumerable<InvestigationDto>>> GetArchivedInvestigations()
        {
            try
            {
                var userId = User.FindFirst(
                    System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized();
                }

                var stationId = await _context.Users
                    .Where(u => u.Id == userId)
                    .Select(u => u.StationId)
                    .FirstOrDefaultAsync();

                if (!stationId.HasValue)
                {
                    return Forbid();
                }

                var investigations = await _investigationService.GetArchivedAsync();

                // Return only archived investigations belonging to this station.
                var stationInvestigations = investigations
                    .Where(i => i.StationId == stationId.Value);

                var result = stationInvestigations.Select(i => new InvestigationDto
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

            // Station Administrators can only view investigations
            // belonging to their own police station.
            if (User.IsInRole("Administrator"))
            {
                var userId = User.FindFirst(
                    System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized();
                }

                var stationId = await _context.Users
                    .Where(u => u.Id == userId)
                    .Select(u => u.StationId)
                    .FirstOrDefaultAsync();

                if (!stationId.HasValue)
                {
                    return Forbid();
                }

                // Hide investigations belonging to other stations.
                if (investigation.StationId != stationId.Value)
                {
                    return NotFound(new
                    {
                        message = $"Investigation with ID {id} was not found."
                    });
                }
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
        [Authorize(Roles = "Administrator")]
        [HttpPost]
        public async Task<ActionResult<InvestigationDto>> CreateInvestigation(
            CreateInvestigationDto dto)
        {
            // Identify the logged-in Station Administrator.
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
                return Unauthorized();

            var stationId = await _context.Users
                .Where(u => u.Id == userId)
                .Select(u => u.StationId)
                .FirstOrDefaultAsync();

            if (stationId == null)
                return Forbid();

            // Ensure the selected lead officer belongs to this station.
            if (dto.InvestigatingOfficerId.HasValue)
            {
                bool officerExists = await _context.PoliceOfficers
                    .AnyAsync(o =>
                        o.Id == dto.InvestigatingOfficerId.Value &&
                        o.StationId == stationId.Value);

                if (!officerExists)
                {
                    return BadRequest(
                        "The selected police officer does not belong to your station.");
                }
            }

            // Ensure all team officers belong to this station.
            if (dto.TeamOfficerIds != null && dto.TeamOfficerIds.Any())
            {
                bool allTeamOfficersBelongToStation =
                    await _context.PoliceOfficers
                        .Where(o => dto.TeamOfficerIds.Contains(o.Id))
                        .CountAsync(o => o.StationId == stationId.Value)
                    == dto.TeamOfficerIds.Distinct().Count();

                if (!allTeamOfficersBelongToStation)
                {
                    return BadRequest(
                        "All team officers must belong to your station.");
                }
            }

            // Create the investigation under the Administrator's station.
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
                StationId = stationId.Value,
                InvestigatingOfficerId = dto.InvestigatingOfficerId
            };

            investigation = await _investigationService.CreateWithTeamAsync(
                investigation,
                dto.TeamOfficerIds);

            // Prepare the response.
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

            int? administratorStationId = null;

            if (isAdministrator)
            {
                var userId = User.FindFirst(
                    System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized();
                }

                administratorStationId = await _context.Users
                    .Where(u => u.Id == userId)
                    .Select(u => u.StationId)
                    .FirstOrDefaultAsync();

                if (!administratorStationId.HasValue)
                {
                    return Forbid();
                }

                // Administrators can update only their own station's cases.
                if (investigation.StationId != administratorStationId.Value)
                {
                    return NotFound();
                }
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
                    .AnyAsync(o =>
                    o.Id == dto.InvestigatingOfficerId.Value &&
                    o.StationId == administratorStationId.Value);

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
                    .CountAsync(o =>
                    selectedTeamIds.Contains(o.Id) &&
                    o.StationId == administratorStationId.Value);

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
        // Only Station Administrators can perform this action
        // on investigations belonging to their own station.
        [Authorize(Roles = "Administrator")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> SoftDeleteInvestigation(int id)
        {
            var userId = User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var stationId = await _context.Users
                .Where(u => u.Id == userId)
                .Select(u => u.StationId)
                .FirstOrDefaultAsync();

            if (!stationId.HasValue)
            {
                return Forbid();
            }

            // Confirm that the investigation belongs to this station.
            bool investigationExists = await _context.Investigations
                .AnyAsync(i =>
                    i.Id == id &&
                    i.StationId == stationId.Value &&
                    !i.IsDeleted);

            if (!investigationExists)
            {
                return NotFound(new
                {
                    message = $"Investigation with ID {id} was not found."
                });
            }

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
        // Only Station Administrators can restore cases belonging to their station.
        [HttpPost("{id}/restore")]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> RestoreInvestigation(int id)
        {
            var userId = User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var stationId = await _context.Users
                .Where(u => u.Id == userId)
                .Select(u => u.StationId)
                .FirstOrDefaultAsync();

            if (!stationId.HasValue)
            {
                return Forbid();
            }

            // Include deleted investigations when checking station ownership.
            bool investigationExists = await _context.Investigations
                .IgnoreQueryFilters()
                .AnyAsync(i =>
                    i.Id == id &&
                    i.StationId == stationId.Value &&
                    i.IsDeleted);

            if (!investigationExists)
            {
                return NotFound(new
                {
                    message = $"Investigation with ID {id} was not found, or it is already active."
                });
            }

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
        // Retrieve officers belonging to the current user's station.
        [HttpGet("officers")]
        public async Task<ActionResult<IEnumerable<PoliceOfficerDto>>> GetPoliceOfficers()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized();
            }

            int? stationId;

            if (User.IsInRole("Administrator"))
            {
                stationId = await _context.Users
                    .Where(u => u.Id == userId)
                    .Select(u => u.StationId)
                    .FirstOrDefaultAsync();
            }
            else if (User.IsInRole("PoliceOfficer"))
            {
                stationId = await _context.PoliceOfficers
                    .Where(o => o.ApplicationUserId == userId)
                    .Select(o => (int?)o.StationId)
                    .FirstOrDefaultAsync();
            }
            else
            {
                return Forbid();
            }

            if (!stationId.HasValue)
            {
                return Forbid();
            }

            var result = await _context.PoliceOfficers
                .Where(o => o.StationId == stationId.Value)
                .Select(o => new PoliceOfficerDto
                {
                    Id = o.Id,
                    Name = o.Name,
                    ServiceNumber = o.ServiceNumber,
                    Rank = o.Rank,
                    EmploymentStatus = o.EmploymentStatus
                })
                .ToListAsync();

            return Ok(result);
        }
    }
}