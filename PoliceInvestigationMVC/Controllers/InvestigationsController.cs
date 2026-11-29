
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PoliceInvestigationMVC.Data;
using PoliceInvestigationMVC.Exceptions;
using PoliceInvestigationMVC.Models;
using Microsoft.AspNetCore.Authorization;
using PoliceInvestigationMVC.Services.Interfaces;
using System;
using System.Linq;

// Handles investigation-related operations, including creating,
// viewing, updating, deleting and validating investigations.
[Authorize(Roles = "Administrator,PoliceOfficer")]
public class InvestigationsController : Controller
{
    // Initializes the controller and provides access to the application database.
    private readonly ApplicationDbContext _context;
    private readonly IInvestigationService _investigationService;
    private readonly string[] _crimeCategories = {
        "Theft", "Robbery","Assault","Murder","Fraud","Housebreaking",
        "Drug-related offence","Other" };

    public InvestigationsController(
    ApplicationDbContext context,
    IInvestigationService investigationService)
    {
        _context = context;
        _investigationService = investigationService;
    }

    private async Task<PoliceOfficer?> GetLoggedInOfficerAsync()
    {
        var userId = User.FindFirst(
            System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrEmpty(userId))
        {
            return null;
        }

        return await _context.PoliceOfficers
            .FirstOrDefaultAsync(o => o.ApplicationUserId == userId);
    }

    // Retrieves investigations through the Service Layer.
    public async Task<IActionResult> Index(int? officerId)
    {
        // Administrators can view all investigations
        // or filter by a specific police officer.
        if (User.IsInRole("Administrator"))
        {
            var investigations = await _investigationService
                .GetForAdministratorAsync(officerId);

            return View(investigations);
        }

        // Identify the logged-in police officer.
        var officer = await GetLoggedInOfficerAsync();

        if (officer == null)
        {
            return Forbid();
        }

        // Officers can only view cases assigned to them
        // or cases where they are investigation team members.
        var officerInvestigations = await _investigationService
            .GetForOfficerAsync(officer.Id);

        return View(officerInvestigations);
    }

    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Archived()
    {
        var archivedInvestigations =
            await _investigationService.GetArchivedAsync();

        return View(archivedInvestigations);
    }

    [HttpPost]
    [Authorize(Roles = "Administrator")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Restore(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        bool restored = await _investigationService
            .RestoreAsync(id.Value);

        if (!restored)
        {
            return NotFound();
        }

        TempData["SuccessMessage"] =
            "Investigation was successfully restored.";

        return RedirectToAction(nameof(Archived));
    }

    // Retrieves investigation details.
    // Administrators can view all cases.
    // Police Officers can only view their assigned cases.
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var investigation = await _investigationService
            .GetByIdAsync(id.Value);

        if (investigation == null)
        {
            return NotFound();
        }

        // Administrators can view all investigation details.
        if (User.IsInRole("Administrator"))
        {
            return View(investigation);
        }

        // Identify the logged-in police officer.
        var officer = await GetLoggedInOfficerAsync();

        if (officer == null)
        {
            return Forbid();
        }

        // Check whether the officer is assigned to this investigation.
        bool isAssigned =
            investigation.InvestigatingOfficerId == officer.Id ||
            investigation.InvestigationOfficers.Any(io =>
                io.PoliceOfficerId == officer.Id);

        if (!isAssigned)
        {
            return Forbid();
        }

        return View(investigation);
    }

    // Displays the investigation registration form and loads the officer options.
    // GET: Investigations/Create
    [Authorize(Roles = "Administrator")]
    public IActionResult Create()
    {
        ViewData["InvestigatingOfficerId"] = new SelectList(
            _context.PoliceOfficers,
            "Id",
            "Name");

        // Loads officers for the multiple-selection team list.
        ViewData["AvailableOfficers"] = new MultiSelectList(
            _context.PoliceOfficers,
            "Id",
            "Name");

        ViewData["CrimeCategory"] = new SelectList(_crimeCategories);

        return View(new Investigation
        {
            Status = "Open",
            DateCreated = DateTime.Now
        });
    }

    // Validates and saves an investigation and its additional team members.
    // POST: Investigations/Create
    [Authorize(Roles = "Administrator")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Complainant,CrimeCategory,Title,Description,CaseType,Priority,InvestigatingOfficerId")]
    Investigation investigation,
        int[]? selectedOfficerIds)
    {
        // Check that the main investigating officer exists.
        bool officerExists = await _context.PoliceOfficers
            .AnyAsync(o => o.Id == investigation.InvestigatingOfficerId);

        if (!officerExists)
        {
            ModelState.AddModelError(
                "InvestigatingOfficerId",
                "Please select a valid investigating officer.");
        }

        // Remove duplicate selections and exclude the main investigating officer.
        var teamOfficerIds = (selectedOfficerIds ?? Array.Empty<int>())
            .Distinct()
            .Where(id => id != investigation.InvestigatingOfficerId)
            .ToArray();

        // Check that every selected team member exists.
        int validOfficerCount = await _context.PoliceOfficers
            .CountAsync(o => teamOfficerIds.Contains(o.Id));

        if (validOfficerCount != teamOfficerIds.Length)
        {
            ModelState.AddModelError(
                "",
                "One or more selected team members are invalid.");
        }

        ModelState.Remove(nameof(Investigation.CaseNumber));

        if (ModelState.IsValid)
        {
            investigation = await _investigationService
                .CreateWithTeamAsync(investigation, teamOfficerIds);

            return RedirectToAction(nameof(Index));
        }

        // Reload dropdown options if validation fails.
        ViewData["InvestigatingOfficerId"] = new SelectList(
            _context.PoliceOfficers,
            "Id",
            "Name",
            investigation.InvestigatingOfficerId);

        ViewData["AvailableOfficers"] = new MultiSelectList(
            _context.PoliceOfficers,
            "Id",
            "Name",
            teamOfficerIds);

        ViewData["CrimeCategory"] = new SelectList(
            _crimeCategories,
            investigation.CrimeCategory);

        return View(investigation);
    }

    // Displays the investigation edit form.
    // Administrators can edit any investigation.
    // Police Officers can only edit their assigned investigations.
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var investigation = await _context.Investigations
            .FirstOrDefaultAsync(i => i.Id == id);

        if (investigation == null)
        {
            return NotFound();
        }

        // Check whether the logged-in officer is assigned to this case.
        if (!User.IsInRole("Administrator"))
        {
            var officer = await GetLoggedInOfficerAsync();

            if (officer == null)
            {
                return Forbid();
            }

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

        // Load existing team members.
        var selectedOfficerIds = await _context.InvestigationOfficers
            .Where(io => io.InvestigationId == investigation.Id)
            .Select(io => io.PoliceOfficerId)
            .ToListAsync();

        ViewData["InvestigatingOfficerId"] = new SelectList(
            _context.PoliceOfficers,
            "Id",
            "Name",
            investigation.InvestigatingOfficerId);

        ViewData["AvailableOfficers"] = new MultiSelectList(
            _context.PoliceOfficers,
            "Id",
            "Name",
            selectedOfficerIds);

        ViewData["CrimeCategory"] = new SelectList(
            _crimeCategories,
            investigation.CrimeCategory);

        return View(investigation);
    }

    // Validates and updates an investigation.
    // Administrators can also manage officer assignments.
    // Police Officers can only update investigation information.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int? id,
        [Bind("Id,CaseNumber,Complainant,CrimeCategory,Title,Description,Status,CaseType,Priority,DateCreated,InvestigatingOfficerId,IsReviewed")]
    Investigation investigation,
        int[]? selectedOfficerIds)
    {
        if (id != investigation.Id)
        {
            return NotFound();
        }

        // Retrieve the original investigation.
        var existingInvestigation = await _context.Investigations
            .FirstOrDefaultAsync(i => i.Id == id);

        if (existingInvestigation == null)
        {
            return NotFound();
        }

        bool isAdministrator = User.IsInRole("Administrator");

        // Check whether a Police Officer is assigned to this case.
        if (!isAdministrator)
        {
            var officer = await GetLoggedInOfficerAsync();

            if (officer == null)
            {
                return Forbid();
            }

            bool isAssigned =
                existingInvestigation.InvestigatingOfficerId == officer.Id ||
                await _context.InvestigationOfficers.AnyAsync(io =>
                    io.InvestigationId == existingInvestigation.Id &&
                    io.PoliceOfficerId == officer.Id);

            if (!isAssigned)
            {
                return Forbid();
            }
        }

        // Validate officer assignments only for Administrators.
        var teamOfficerIds = Array.Empty<int>();

        if (isAdministrator)
        {
            if (investigation.InvestigatingOfficerId.HasValue &&
                !await _context.PoliceOfficers.AnyAsync(
                    o => o.Id == investigation.InvestigatingOfficerId.Value))
            {
                ModelState.AddModelError(
                    "InvestigatingOfficerId",
                    "Please select a valid investigating officer.");
            }

            teamOfficerIds = (selectedOfficerIds ?? Array.Empty<int>())
                .Distinct()
                .Where(officerId =>
                    officerId != investigation.InvestigatingOfficerId)
                .ToArray();

            int validOfficerCount = await _context.PoliceOfficers
                .CountAsync(o => teamOfficerIds.Contains(o.Id));

            if (validOfficerCount != teamOfficerIds.Length)
            {
                ModelState.AddModelError(
                    "",
                    "One or more selected team members are invalid.");
            }
        }

        // Validate investigation status.
        var allowedStatuses = new[]
        {
            "Open", "In Progress", "Under Review", "Closed"
        };

        if (!allowedStatuses.Contains(investigation.Status))
        {
            ModelState.AddModelError(
                "Status",
                "Please select a valid investigation status.");
        }

        if (isAdministrator &&
            investigation.Status == "Closed" &&
            !investigation.IsReviewed)
        {
            ModelState.AddModelError(
                "IsReviewed",
                "The investigation must be reviewed before it can be closed.");
        }

        if (ModelState.IsValid)
        {
            bool updated = await _investigationService
                .UpdateInvestigationWithTeamAsync(
                    investigation,
                    teamOfficerIds,
                    isAdministrator);

            if (!updated)
            {
                return NotFound();
            }

            return RedirectToAction(
                nameof(Details),
                new { id = investigation.Id });
        }

        // Reload dropdowns if validation fails.
        ViewData["InvestigatingOfficerId"] = new SelectList(
            _context.PoliceOfficers,
            "Id",
            "Name",
            investigation.InvestigatingOfficerId);

        var selectedTeamIds = isAdministrator
            ? teamOfficerIds
            : await _context.InvestigationOfficers
                .Where(io => io.InvestigationId == investigation.Id)
                .Select(io => io.PoliceOfficerId)
                .ToArrayAsync();

        ViewData["AvailableOfficers"] = new MultiSelectList(
            _context.PoliceOfficers,
            "Id",
            "Name",
            selectedTeamIds);

        ViewData["CrimeCategory"] = new SelectList(
            _crimeCategories,
            investigation.CrimeCategory);

        return View(investigation);
    }

    // Displays the confirmation page before soft-deleting.
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var investigation = await _investigationService
            .GetByIdAsync(id.Value);

        if (investigation == null)
        {
            return NotFound();
        }

        return View(investigation);
    }

    // Soft-deletes the investigation.
    [HttpPost, ActionName("Delete")]
    [Authorize(Roles = "Administrator")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        bool deleted = await _investigationService
            .SoftDeleteAsync(id.Value);

        if (!deleted)
        {
            return NotFound();
        }

        TempData["SuccessMessage"] =
            "Investigation was successfully archived.";

        return RedirectToAction(nameof(Index));
    }

    // Displays the assignment page for an investigation.
    // Only Administrators can assign or reassign investigations.
    [HttpGet]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Assign(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var investigation = await _context.Investigations
            .Include(i => i.InvestigatingOfficer)
            .FirstOrDefaultAsync(i => i.Id == id);

        if (investigation == null)
        {
            return NotFound();
        }

        ViewData["OfficerId"] = new SelectList(
            await _context.PoliceOfficers
                .OrderBy(o => o.Name)
                .ToListAsync(),
            "Id",
            "Name",
            investigation.InvestigatingOfficerId);

        return View(investigation);
    }

    // Saves the selected officer's case assignment.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Assign(int id, int officerId)
    {
        var investigation = await _context.Investigations
            .FirstOrDefaultAsync(i => i.Id == id);

        if (investigation == null)
        {
            return NotFound();
        }

        // Confirm that the selected officer exists.
        var officerExists = await _context.PoliceOfficers
            .AnyAsync(o => o.Id == officerId);

        if (!officerExists)
        {
            ModelState.AddModelError(
                "officerId",
                "Please select a valid police officer.");

            ViewData["OfficerId"] = new SelectList(
                await _context.PoliceOfficers
                    .OrderBy(o => o.Name)
                    .ToListAsync(),
                "Id",
                "Name");

            return View(investigation);
        }

        // Assign the investigation to the selected officer.
        investigation.InvestigatingOfficerId = officerId;

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] =
            "Investigation successfully assigned to the police officer.";

        return RedirectToAction(nameof(Index));
    }

    // Checks whether an investigation exists in the database using its ID.
    private bool InvestigationExists(int? id)
    {
        return _context.Investigations.Any(e => e.Id == id);
    }

    // Provides investigation summaries and statistics using LINQ queries.
    //Returns a summary of investigations.
    public async Task<IActionResult> CaseSummary()
    {
        var investigations = await _context.Investigations
            .Select(i => new
            {
                i.CaseNumber,
                i.Title,
                i.Status
            })
            .ToListAsync();

        return Json(investigations);
    }

    //Counts investigations with Open status.
    public async Task<IActionResult> OpenCaseCount()
    {
        int count = await _context.Investigations
            .CountAsync(i => i.Status == "Open");

        return Content($"Total open investigations: {count}");
    }

    //Checks whether any open investigations exist.
    public async Task<IActionResult> HasOpenCases()
    {
        bool hasOpenCases = await _context.Investigations
            .AnyAsync(i => i.Status == "Open");

        return Content(
            hasOpenCases
                ? "Open investigations exist."
                : "No open investigations found.");
    }

    //Checks whether all investigations have case numbers.
    public async Task<IActionResult> CheckCaseNumbers()
    {
        bool allHaveCaseNumbers = await _context.Investigations
            .AllAsync(i => !string.IsNullOrWhiteSpace(i.CaseNumber));

        return Content(
            allHaveCaseNumbers
                ? "All investigations have a case number."
                : "Some investigations are missing a case number.");
    }

    //	Groups investigations according to their status.
    public async Task<IActionResult> CasesByStatus()
    {
        var cases = await _context.Investigations
            .GroupBy(i => i.Status)
            .Select(g => new
            {
                Status = g.Key,
                Total = g.Count()
            })
            .ToListAsync();

        return Json(cases);
    }

    //	Calculates the average age of investigations in days.
    public async Task<IActionResult> AverageCaseAge()
    {
        var dates = await _context.Investigations
            .Select(i => i.DateCreated)
            .ToListAsync();

        if (dates.Count == 0)
        {
            return Content("There are no investigations to calculate.");
        }

        double averageDays = dates
            .Average(date => (DateTime.Now - date).TotalDays);

        return Content(
            $"Average investigation age: {averageDays:F1} days");
    }

    // Validates investigation closure using the application's business rules.
    private void ValidateInvestigationClosure(
        string status, 
        bool reviewed)
    {
        if (status != "Open")
        {
            throw new InvestigationException(
                "Only open investigations can be closed.");
        }

        if (!reviewed)
        {
            throw new InvestigationException(
                "The investigation must be reviewed first.");
        }
    }

    // Demonstrates the use of generics to return investigation results.
    public async Task<IActionResult> TestGeneric()
    {
        var investigation = await _context.Investigations
            .FirstOrDefaultAsync();

        var result = new OperationResult<Investigation>
        {
            Success = investigation != null,
            Message = investigation != null
                ? "Investigation found successfully."
                : "No investigations found.",
            Data = investigation
        };

        return Json(result);
    }

    // Defines a delegate that checks whether an investigation meets a condition.
    private delegate bool InvestigationCheck(Investigation investigation);

    // Demonstrates how delegates can be used to check investigation priority.
    public async Task<IActionResult> TestDelegate()
    {
        var investigation = await _context.Investigations
            .FirstOrDefaultAsync();

        if (investigation == null)
        {
            return Content("No investigations found.");
        }

        InvestigationCheck isHighPriority =
            i => i.Priority == "High";

        bool result = isHighPriority(investigation);

        return Content(
            result
                ? "This investigation has high priority."
                : "This investigation does not have high priority.");
    }

    // Demonstrates how events can notify the application when an investigation is created.
    public IActionResult TestInvestigationEvent()
    {
        var service = new InvestigationEventService();

        string message = "No event received.";

        service.InvestigationCreated += (sender, investigation) =>
        {
            message = $"Investigation created: {investigation.CaseNumber}";
        };

        var testInvestigation = new Investigation
        {
            CaseNumber = "TEST-001",
            Title = "Test Investigation",
            Status = "Open",
            Priority = "High",
            CaseType = "Test",
            Description = "Testing the investigation event."
        };

        service.NotifyInvestigationCreated(testInvestigation);

        return Content(message);
    }

    // Demonstrates custom exception handling for investigation business rules.
    public IActionResult TestInvestigationException()
    {
        try
        {
            ValidateInvestigationClosure("Open", false);

            return Content("Investigation passed validation.");
        }
        catch (InvestigationException ex)
        {
            return Content($"Business rule error: {ex.Message}");
        }
    }

    // Retrieves investigations filtered by priority and status.
    //Retrieves high-priority investigations.
    public async Task<IActionResult> HighPriorityCases()
    {
        InvestigationCheck isHighPriority =
            i => i.Priority == "High";

        var investigations = await _context.Investigations
            .ToListAsync();

        var highPriorityCases = investigations
            .Where(i => isHighPriority(i))
            .ToList();

        return Json(highPriorityCases);
    }
    //Retrieves closed investigations.
    public async Task<IActionResult> ClosedCases()
    {
        var closedCases = await _context.Investigations
            .Where(i => i.Status == "Closed")
            .ToListAsync();

        return Json(closedCases);
    }

}
