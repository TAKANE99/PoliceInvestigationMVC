
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PoliceInvestigationMVC.ApiServices;
using PoliceInvestigationMVC.Data;
using PoliceInvestigationMVC.Exceptions;
using PoliceInvestigationMVC.Models;
using System;
using System.Linq;

// Handles investigation-related operations, including creating,
// viewing, updating, deleting and validating investigations.
[Authorize(Roles = "Administrator,PoliceOfficer")]
public class InvestigationsController : Controller
{
    // Initializes the controller and provides access to the application database.
    private readonly ApplicationDbContext _context;
    private readonly ApiCommunicationService _apiCommunicationService;
    private readonly string[] _crimeCategories = {
        "Theft", "Robbery","Assault","Murder","Fraud","Housebreaking",
        "Drug-related offence","Other" };

    public InvestigationsController(
    ApplicationDbContext context,
    ApiCommunicationService apiCommunicationService)
    {
        _context = context;
        _apiCommunicationService = apiCommunicationService;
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

    // Retrieves investigations through the API.
    public async Task<IActionResult> Index(int? officerId)
    {
        // Administrators can view all investigations
        // or filter by a specific police officer.
        if (User.IsInRole("Administrator"))
        {
            var apiInvestigations = await _apiCommunicationService
                .GetInvestigationsAsync(officerId);

            var investigations = apiInvestigations.Select(i =>
                new Investigation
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
                    InvestigatingOfficerName = i.InvestigatingOfficerName
                }).ToList();

            return View(investigations);
        }

        // Identify the logged-in police officer.
        var officer = await GetLoggedInOfficerAsync();

        if (officer == null)
        {
            return Forbid();
        }

        // The API identifies the logged-in officer using the JWT
        // and returns only investigations assigned to that officer.
        var officerApiInvestigations = await _apiCommunicationService
            .GetInvestigationsAsync();

        var officerInvestigations = officerApiInvestigations.Select(i =>
            new Investigation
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
                InvestigatingOfficerId = i.InvestigatingOfficerId
            }).ToList();

        return View(officerInvestigations);
    }

    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Archived()
    {
        var apiInvestigations =
            await _apiCommunicationService.GetArchivedInvestigationsAsync();

        var archivedInvestigations = apiInvestigations.Select(i => new Investigation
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
            InvestigatingOfficerName = i.InvestigatingOfficerName
        }).ToList();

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

        bool restored = await _apiCommunicationService
            .RestoreInvestigationAsync(id.Value);

        if (!restored)
        {
            return NotFound();
        }

        TempData["SuccessMessage"] =
            "Investigation was successfully restored.";

        return RedirectToAction(nameof(Archived));
    }

    // Retrieves investigation details through the API.
    // Access permissions are enforced by the API.
    [Authorize(Roles = "Administrator,PoliceOfficer")]
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var apiInvestigation =
            await _apiCommunicationService.GetInvestigationByIdAsync(id.Value);

        if (apiInvestigation == null)
        {
            return NotFound();
        }

        var investigation = new Investigation
        {
            Id = apiInvestigation.Id,
            CaseNumber = apiInvestigation.CaseNumber,
            Complainant = apiInvestigation.Complainant,
            CrimeCategory = apiInvestigation.CrimeCategory,
            Title = apiInvestigation.Title,
            Description = apiInvestigation.Description,
            Status = apiInvestigation.Status,
            IsReviewed = apiInvestigation.IsReviewed,
            CaseType = apiInvestigation.CaseType,
            Priority = apiInvestigation.Priority,
            DateCreated = apiInvestigation.DateCreated,
            InvestigatingOfficerId = apiInvestigation.InvestigatingOfficerId,
            InvestigatingOfficerName = apiInvestigation.InvestigatingOfficerName,

            InvestigationOfficers = apiInvestigation.InvestigationOfficers
            .Select(member => new InvestigationOfficer
            {
                TeamRole = member.TeamRole,
                AssignedDate = member.AssignedDate,

                PoliceOfficer = new PoliceOfficer
                {
                    Name = member.PoliceOfficerName
                }
            })
            .ToList()
        };

        return View(investigation);
    }

    // Displays the investigation registration form and loads officer options through the API.
    // GET: Investigations/Create
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Create()
    {
        // Retrieve active police officers through the API.
        var officers = await _apiCommunicationService.GetPoliceOfficersAsync();

        // Populate the main investigating officer dropdown.
        ViewData["InvestigatingOfficerId"] = new SelectList(
            officers,
            "Id",
            "Name");

        // Populate the multiple-selection investigation team list.
        ViewData["AvailableOfficers"] = new MultiSelectList(
            officers,
            "Id",
            "Name");

        ViewData["CrimeCategory"] = new SelectList(_crimeCategories);

        return View(new Investigation
        {
            Status = "Open",
            DateCreated = DateTime.Now
        });
    }

    // Validates and sends an investigation and its additional team members to the API.
    // POST: Investigations/Create
    [Authorize(Roles = "Administrator")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Complainant,CrimeCategory,Title,Description,CaseType,Priority,InvestigatingOfficerId")]
    Investigation investigation,
        int[]? selectedOfficerIds)
    {
        // Remove duplicate selections and exclude the main investigating officer.
        var teamOfficerIds = (selectedOfficerIds ?? Array.Empty<int>())
            .Distinct()
            .Where(id => id != investigation.InvestigatingOfficerId)
            .ToArray();

        ModelState.Remove(nameof(Investigation.CaseNumber));

        if (ModelState.IsValid)
        {
            var createDto = new CreateInvestigationDto
            {
                Complainant = investigation.Complainant,
                CrimeCategory = investigation.CrimeCategory,
                Title = investigation.Title,
                Description = investigation.Description,
                CaseType = investigation.CaseType,
                Priority = investigation.Priority,
                Status = "Open",
                InvestigatingOfficerId = investigation.InvestigatingOfficerId,
                TeamOfficerIds = teamOfficerIds
            };

            var result = await _apiCommunicationService
                .CreateInvestigationAsync(createDto);

            if (result != null)
            {
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(
                "",
                "The investigation could not be created. Please try again.");
        }

        // Reload dropdown options if validation fails.
        var officers = await _apiCommunicationService.GetPoliceOfficersAsync();

        ViewData["InvestigatingOfficerId"] = new SelectList(
            officers,
            "Id",
            "Name",
            investigation.InvestigatingOfficerId);

        ViewData["AvailableOfficers"] = new MultiSelectList(
            officers,
            "Id",
            "Name",
            teamOfficerIds);

        ViewData["CrimeCategory"] = new SelectList(
            _crimeCategories,
            investigation.CrimeCategory);

        return View(investigation);
    }

    // Displays the investigation edit form using data retrieved from the API.
    // The API checks whether the logged-in user is authorised to access the case.
    [HttpGet]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        // Retrieve the investigation through the API.
        var investigationDto = await _apiCommunicationService
            .GetInvestigationByIdAsync(id.Value);

        if (investigationDto == null)
        {
            return NotFound();
        }

        // Convert the API response DTO into the MVC model.
        var investigation = new Investigation
        {
            Id = investigationDto.Id,
            CaseNumber = investigationDto.CaseNumber,
            Complainant = investigationDto.Complainant,
            CrimeCategory = investigationDto.CrimeCategory,
            Title = investigationDto.Title,
            Description = investigationDto.Description,
            Status = investigationDto.Status,
            IsReviewed = investigationDto.IsReviewed,
            CaseType = investigationDto.CaseType,
            Priority = investigationDto.Priority,
            DateCreated = investigationDto.DateCreated,
            InvestigatingOfficerId = investigationDto.InvestigatingOfficerId
        };

        // Retrieve active police officers through the API.
        var officers = await _apiCommunicationService.GetPoliceOfficersAsync();

        // Preserve the existing investigation team assignments.
        var selectedOfficerIds = investigationDto.TeamOfficerIds;

        ViewData["InvestigatingOfficerId"] = new SelectList(
            officers,
            "Id",
            "Name",
            investigation.InvestigatingOfficerId);

        ViewData["AvailableOfficers"] = new MultiSelectList(
            officers,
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

        // Retrieve the original investigation through the API.
        var apiInvestigation = await _apiCommunicationService
            .GetInvestigationByIdAsync(id.Value);

        if (apiInvestigation == null)
        {
            return NotFound();
        }

        bool isAdministrator = User.IsInRole("Administrator");

        // Police Officers cannot change administrative assignments.
        // The API independently verifies that the officer is assigned.
        if (!isAdministrator)
        {
            investigation.InvestigatingOfficerId =
                apiInvestigation.InvestigatingOfficerId;

            investigation.IsReviewed = apiInvestigation.IsReviewed;
        }

        var teamOfficerIds = Array.Empty<int>();

        if (isAdministrator)
        {
            var officers = await _apiCommunicationService
                .GetPoliceOfficersAsync();

            if (investigation.InvestigatingOfficerId.HasValue &&
                !officers.Any(o =>
                    o.Id == investigation.InvestigatingOfficerId.Value))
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

            if (teamOfficerIds.Any(teamId =>
                !officers.Any(o => o.Id == teamId)))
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
            var updateDto = new UpdateInvestigationDto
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
                TeamOfficerIds = teamOfficerIds
            };

            bool updated = await _apiCommunicationService
                .UpdateInvestigationAsync(id.Value, updateDto);

            if (!updated)
            {
                return NotFound();
            }

            return RedirectToAction(
                nameof(Details),
                new { id = investigation.Id });
        }

        // Reload dropdowns through the API if validation fails.
        var availableOfficers = await _apiCommunicationService
            .GetPoliceOfficersAsync();

        ViewData["InvestigatingOfficerId"] = new SelectList(
            availableOfficers,
            "Id",
            "Name",
            investigation.InvestigatingOfficerId);

        var selectedTeamIds = isAdministrator
            ? teamOfficerIds
            : apiInvestigation.TeamOfficerIds.ToArray();

        ViewData["AvailableOfficers"] = new MultiSelectList(
            availableOfficers,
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

        var investigation = await _apiCommunicationService
            .GetInvestigationByIdAsync(id.Value);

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

        bool deleted = await _apiCommunicationService
            .SoftDeleteInvestigationAsync(id.Value);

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

        // Retrieve investigation through the API.
        var apiInvestigation =
            await _apiCommunicationService.GetInvestigationByIdAsync(id.Value);

        if (apiInvestigation == null)
        {
            return NotFound();
        }

        // Map API DTO to MVC Investigation model.
        var investigation = new Investigation
        {
            Id = apiInvestigation.Id,
            CaseNumber = apiInvestigation.CaseNumber,
            Complainant = apiInvestigation.Complainant,
            CrimeCategory = apiInvestigation.CrimeCategory,
            Title = apiInvestigation.Title,
            Description = apiInvestigation.Description,
            Status = apiInvestigation.Status,
            IsReviewed = apiInvestigation.IsReviewed,
            CaseType = apiInvestigation.CaseType,
            Priority = apiInvestigation.Priority,
            DateCreated = apiInvestigation.DateCreated,
            InvestigatingOfficerId = apiInvestigation.InvestigatingOfficerId,
            InvestigatingOfficerName = apiInvestigation.InvestigatingOfficerName
        };

        // Retrieve police officers through the API.
        var officers = await _apiCommunicationService.GetPoliceOfficersAsync();

        ViewData["OfficerId"] = new SelectList(
            officers,
            "Id",
            "Name",
            investigation.InvestigatingOfficerId);

        return View(investigation);
    }

    // Saves the selected officer's case assignment through the API.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Assign(int id, int officerId)
    {
        // Retrieve the existing investigation through the API.
        var apiInvestigation =
            await _apiCommunicationService.GetInvestigationByIdAsync(id);

        if (apiInvestigation == null)
        {
            return NotFound();
        }

        // Retrieve available police officers through the API.
        var officers =
            await _apiCommunicationService.GetPoliceOfficersAsync();

        // Validate the selected officer.
        if (!officers.Any(o => o.Id == officerId))
        {
            ModelState.AddModelError(
                "officerId",
                "Please select a valid police officer.");

            var invalidInvestigation = new Investigation
            {
                Id = apiInvestigation.Id,
                CaseNumber = apiInvestigation.CaseNumber,
                Title = apiInvestigation.Title,
                InvestigatingOfficerId = apiInvestigation.InvestigatingOfficerId,
                InvestigatingOfficerName = apiInvestigation.InvestigatingOfficerName
            };

            ViewData["OfficerId"] = new SelectList(
                officers,
                "Id",
                "Name",
                apiInvestigation.InvestigatingOfficerId);

            return View(invalidInvestigation);
        }

        // Prepare the update request.
        var updateDto = new UpdateInvestigationDto
        {
            Id = apiInvestigation.Id,
            CaseNumber = apiInvestigation.CaseNumber,
            Complainant = apiInvestigation.Complainant,
            CrimeCategory = apiInvestigation.CrimeCategory,
            Title = apiInvestigation.Title,
            Description = apiInvestigation.Description,
            Status = apiInvestigation.Status,
            IsReviewed = apiInvestigation.IsReviewed,
            CaseType = apiInvestigation.CaseType,
            Priority = apiInvestigation.Priority,
            DateCreated = apiInvestigation.DateCreated,
            InvestigatingOfficerId = officerId,
            TeamOfficerIds = apiInvestigation.TeamOfficerIds.ToArray()
        };

        // Update the investigation through the API.
        bool updated = await _apiCommunicationService
            .UpdateInvestigationAsync(id, updateDto);

        if (!updated)
        {
            return NotFound();
        }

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
        var investigations = await _apiCommunicationService
            .GetCaseSummaryAsync();

        return Json(investigations);
    }

    // Counts investigations with Open status using the API.
    public async Task<IActionResult> OpenCaseCount()
    {
        int count = await _apiCommunicationService
            .GetOpenCaseCountAsync();

        return Content($"Total open investigations: {count}");
    }

    // Checks whether any open investigations exist through the API.
    public async Task<IActionResult> HasOpenCases()
    {
        bool hasOpenCases = await _apiCommunicationService
            .HasOpenCasesAsync();

        return Content(
            hasOpenCases
                ? "Open investigations exist."
                : "No open investigations found.");
    }

    // Checks whether all investigations have case numbers.
    public async Task<IActionResult> CheckCaseNumbers()
    {
        bool allHaveCaseNumbers = await _apiCommunicationService
            .CheckCaseNumbersAsync();

        return Content(
            allHaveCaseNumbers
                ? "All investigations have a case number."
                : "Some investigations are missing a case number.");
    }

    // Groups investigations according to their status using the API.
    public async Task<IActionResult> CasesByStatus()
    {
        var cases = await _apiCommunicationService
            .GetCasesByStatusAsync();

        return Json(cases);
    }

    // Calculates the average age of investigations through the API.
    public async Task<IActionResult> AverageCaseAge()
    {
        var result = await _apiCommunicationService
            .GetAverageCaseAgeAsync();

        if (!result.HasInvestigations)
        {
            return Content("There are no investigations to calculate.");
        }

        return Content(
            $"Average investigation age: {result.AverageDays:F1} days");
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
        var investigationDto =
            await _apiCommunicationService.GetFirstInvestigationAsync();

        Investigation? investigation = null;

        if (investigationDto != null)
        {
            investigation = new Investigation
            {
                Id = investigationDto.Id,
                CaseNumber = investigationDto.CaseNumber,
                Complainant = investigationDto.Complainant,
                CrimeCategory = investigationDto.CrimeCategory,
                Title = investigationDto.Title,
                Description = investigationDto.Description,
                Status = investigationDto.Status,
                IsReviewed = investigationDto.IsReviewed,
                CaseType = investigationDto.CaseType,
                Priority = investigationDto.Priority,
                DateCreated = investigationDto.DateCreated,
                InvestigatingOfficerId = investigationDto.InvestigatingOfficerId,
                InvestigatingOfficerName = investigationDto.InvestigatingOfficerName
            };
        }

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
        var dto = await _apiCommunicationService
            .GetFirstInvestigationForDelegateAsync();

        if (dto == null)
        {
            return Content("No investigations found.");
        }

        var investigation = new Investigation
        {
            Id = dto.Id,
            CaseNumber = dto.CaseNumber,
            Complainant = dto.Complainant,
            CrimeCategory = dto.CrimeCategory,
            Title = dto.Title,
            Description = dto.Description,
            Status = dto.Status,
            IsReviewed = dto.IsReviewed,
            CaseType = dto.CaseType,
            Priority = dto.Priority,
            DateCreated = dto.DateCreated,
            InvestigatingOfficerId = dto.InvestigatingOfficerId,
            InvestigatingOfficerName = dto.InvestigatingOfficerName
        };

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
        var service = new PoliceInvestigationMVC.Services.Implementations.InvestigationEventService();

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

    // Retrieves high-priority investigations through the API.
    public async Task<IActionResult> HighPriorityCases()
    {
        var investigations = await _apiCommunicationService
            .GetHighPriorityCasesAsync();

        return Json(investigations);
    }

    // Retrieves closed investigations through the API.
    public async Task<IActionResult> ClosedCases()
    {
        var investigations = await _apiCommunicationService
            .GetClosedCasesAsync();

        return Json(investigations);
    }

}
