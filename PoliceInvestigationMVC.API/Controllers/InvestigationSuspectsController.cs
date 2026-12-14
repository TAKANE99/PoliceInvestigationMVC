using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoliceInvestigationMVC.API.DTOs;
using PoliceInvestigationMVC.Data;
using PoliceInvestigationMVC.Models;
using System.Net;
using System.Security.Claims;

namespace PoliceInvestigationMVC.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Administrator,PoliceOfficer")]
    public class InvestigationSuspectsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;

        private const long MaxFileSize = 10 * 1024 * 1024;

        private static readonly string[] PhotoExtensions =
            { ".jpg", ".jpeg", ".png" };

        private static readonly string[] DocumentExtensions =
            { ".jpg", ".jpeg", ".png", ".pdf" };

        public InvestigationSuspectsController(
            ApplicationDbContext context,
            IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        // Identify the Police Officer linked to the logged-in account.
        private async Task<PoliceOfficer?> GetLoggedInOfficerAsync()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return null;

            return await _context.PoliceOfficers
                .FirstOrDefaultAsync(o =>
                    o.ApplicationUserId == userId);
        }

        // Confirm that an officer is the lead investigator.
        private async Task<bool> IsLeadOfficerAsync(int investigationId)
        {
            var officer = await GetLoggedInOfficerAsync();

            if (officer == null)
                return false;

            return await _context.Investigations.AnyAsync(i =>
                i.Id == investigationId &&
                i.InvestigatingOfficerId == officer.Id);
        }

        // Administrators can access all suspects.
        // Police Officers can access suspects linked to their lead investigations.
        private IQueryable<InvestigationSuspect> GetAccessibleSuspects()
        {
            var query = _context.InvestigationSuspects
                .Include(s => s.Investigation)
                .AsQueryable();

            if (User.IsInRole("Administrator"))
                return query;

            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            return query.Where(s =>
                s.Investigation != null &&
                s.Investigation.InvestigatingOfficer != null &&
                s.Investigation.InvestigatingOfficer.ApplicationUserId == userId);
        }

        // Map the database entity to the API response DTO.
        private static InvestigationSuspectDto MapSuspect(
            InvestigationSuspect suspect)
        {
            return new InvestigationSuspectDto
            {
                Id = suspect.Id,
                InvestigationId = suspect.InvestigationId,
                CaseNumber = suspect.Investigation?.CaseNumber,
                FullName = suspect.FullName,
                IDNumber = suspect.IDNumber,
                ContactNumber = suspect.ContactNumber,
                PhysicalDescription = suspect.PhysicalDescription,
                IdentificationStatus = suspect.IdentificationStatus,
                ArrestStatus = suspect.ArrestStatus,
                IdentificationMethod = suspect.IdentificationMethod,
                Notes = suspect.Notes,
                DateRecorded = suspect.DateRecorded,
                IDPhotoFileName = suspect.IDPhotoFileName,
                IDCopyFileName = suspect.IDCopyFileName
            };
        }

        // GET: api/InvestigationSuspects
        // Administrators see all records.
        // Officers see records linked to their lead investigations.
        [HttpGet]
        public async Task<ActionResult<IEnumerable<InvestigationSuspectDto>>>
            GetSuspects([FromQuery] string? searchString)
        {
            var suspects = GetAccessibleSuspects();

            if (!User.IsInRole("Administrator") &&
                await GetLoggedInOfficerAsync() == null)
            {
                return Forbid();
            }

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                suspects = suspects.Where(s =>
                    (s.FullName != null &&
                     s.FullName.Contains(searchString)) ||
                    (s.IDNumber != null &&
                     s.IDNumber.Contains(searchString)) ||
                    (s.Investigation != null &&
                     s.Investigation.CaseNumber.Contains(searchString)));
            }

            var result = await suspects
                .OrderByDescending(s => s.DateRecorded)
                .Select(s => new InvestigationSuspectDto
                {
                    Id = s.Id,
                    InvestigationId = s.InvestigationId,
                    CaseNumber = s.Investigation!.CaseNumber,
                    FullName = s.FullName,
                    IDNumber = s.IDNumber,
                    ContactNumber = s.ContactNumber,
                    PhysicalDescription = s.PhysicalDescription,
                    IdentificationStatus = s.IdentificationStatus,
                    ArrestStatus = s.ArrestStatus,
                    IdentificationMethod = s.IdentificationMethod,
                    Notes = s.Notes,
                    DateRecorded = s.DateRecorded,
                    IDPhotoFileName = s.IDPhotoFileName,
                    IDCopyFileName = s.IDCopyFileName
                })
                .ToListAsync();

            return Ok(result);
        }

        // GET: api/InvestigationSuspects/by-investigation/10
        [HttpGet("by-investigation/{investigationId:int}")]
        public async Task<ActionResult<IEnumerable<InvestigationSuspectDto>>>
            GetByInvestigation(int investigationId)
        {
            var investigation = await _context.Investigations
                .FirstOrDefaultAsync(i => i.Id == investigationId);

            if (investigation == null)
                return NotFound();

            if (User.IsInRole("PoliceOfficer"))
            {
                if (!await IsLeadOfficerAsync(investigationId))
                    return Forbid();
            }

            var suspects = await _context.InvestigationSuspects
                .Where(s => s.InvestigationId == investigationId)
                .Include(s => s.Investigation)
                .OrderByDescending(s => s.DateRecorded)
                .ToListAsync();

            return Ok(suspects.Select(MapSuspect));
        }

        // GET: api/InvestigationSuspects/5
        [HttpGet("{id:int}")]
        public async Task<ActionResult<InvestigationSuspectDto>>
            GetSuspect(int id)
        {
            var suspect = await GetAccessibleSuspects()
                .FirstOrDefaultAsync(s => s.Id == id);

            if (suspect == null)
            {
                if (User.IsInRole("PoliceOfficer") &&
                    await GetLoggedInOfficerAsync() == null)
                    return Forbid();

                return NotFound();
            }

            return Ok(MapSuspect(suspect));
        }

        // GET: api/InvestigationSuspects/investigations/dropdown
        // Load only investigations the current user may use.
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

        // POST: api/InvestigationSuspects
        [HttpPost]
        [Authorize(Roles = "PoliceOfficer")]
        [Consumes("multipart/form-data")]
        public async Task<ActionResult<InvestigationSuspectDto>>
            CreateSuspect([FromForm] CreateInvestigationSuspectDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            if (!await IsLeadOfficerAsync(dto.InvestigationId))
                return Forbid();

            var officer = await GetLoggedInOfficerAsync();

            if (officer == null)
                return Forbid();

            var photoError = ValidateFile(
                dto.IDPhoto, PhotoExtensions, "photograph");

            var documentError = ValidateFile(
                dto.IDCopy, DocumentExtensions, "ID copy");

            if (photoError != null)
                ModelState.AddModelError("IDPhoto", photoError);

            if (documentError != null)
                ModelState.AddModelError("IDCopy", documentError);

            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var suspect = new InvestigationSuspect
            {
                InvestigationId = dto.InvestigationId,
                FullName = dto.FullName,
                IDNumber = dto.IDNumber,
                ContactNumber = dto.ContactNumber,
                PhysicalDescription = dto.PhysicalDescription,
                IdentificationStatus = dto.IdentificationStatus,
                ArrestStatus = dto.ArrestStatus,
                IdentificationMethod = dto.IdentificationMethod,
                Notes = dto.Notes,
                DateRecorded = DateTime.Now
            };

            try
            {
                // Save uploaded files in the API's private storage.
                if (dto.IDPhoto != null && dto.IDPhoto.Length > 0)
                {
                    var photo = await SaveFileAsync(dto.IDPhoto);
                    suspect.IDPhotoFileName = photo.OriginalName;
                    suspect.IDPhotoFilePath = photo.RelativePath;
                }

                if (dto.IDCopy != null && dto.IDCopy.Length > 0)
                {
                    var copy = await SaveFileAsync(dto.IDCopy);
                    suspect.IDCopyFileName = copy.OriginalName;
                    suspect.IDCopyFilePath = copy.RelativePath;
                }

                _context.InvestigationSuspects.Add(suspect);
                await _context.SaveChangesAsync();

                await _context.Entry(suspect)
                    .Reference(s => s.Investigation)
                    .LoadAsync();

                return Ok(MapSuspect(suspect));
            }
            catch
            {
                return StatusCode(500,
                    "An error occurred while saving the suspect record.");
            }
        }

        // PUT: api/InvestigationSuspects/5
        [HttpPut("{id:int}")]
        [Authorize(Roles = "PoliceOfficer")]
        [Consumes("multipart/form-data")]
        public async Task<ActionResult<InvestigationSuspectDto>>
            UpdateSuspect(
                int id,
                [FromForm] UpdateInvestigationSuspectDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var suspect = await _context.InvestigationSuspects
                .Include(s => s.Investigation)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (suspect == null)
                return NotFound();

            if (!await IsLeadOfficerAsync(suspect.InvestigationId))
                return Forbid();

            var photoError = ValidateFile(
                dto.IDPhoto, PhotoExtensions, "photograph");

            var documentError = ValidateFile(
                dto.IDCopy, DocumentExtensions, "ID copy");

            if (photoError != null)
                ModelState.AddModelError("IDPhoto", photoError);

            if (documentError != null)
                ModelState.AddModelError("IDCopy", documentError);

            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            suspect.FullName = dto.FullName;
            suspect.IDNumber = dto.IDNumber;
            suspect.ContactNumber = dto.ContactNumber;
            suspect.PhysicalDescription = dto.PhysicalDescription;
            suspect.IdentificationStatus = dto.IdentificationStatus;
            suspect.ArrestStatus = dto.ArrestStatus;
            suspect.IdentificationMethod = dto.IdentificationMethod;
            suspect.Notes = dto.Notes;

            try
            {
                // Replace a document only when a new file is supplied.
                // Existing files are retained and are not deleted.
                if (dto.IDPhoto != null && dto.IDPhoto.Length > 0)
                {
                    var photo = await SaveFileAsync(dto.IDPhoto);
                    suspect.IDPhotoFileName = photo.OriginalName;
                    suspect.IDPhotoFilePath = photo.RelativePath;
                }

                if (dto.IDCopy != null && dto.IDCopy.Length > 0)
                {
                    var copy = await SaveFileAsync(dto.IDCopy);
                    suspect.IDCopyFileName = copy.OriginalName;
                    suspect.IDCopyFilePath = copy.RelativePath;
                }

                await _context.SaveChangesAsync();

                return Ok(MapSuspect(suspect));
            }
            catch
            {
                return StatusCode(500,
                    "An error occurred while updating the suspect record.");
            }
        }

        // DELETE: api/InvestigationSuspects/5
        // Permanent deletion is prohibited by the existing application rules.
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteSuspect(int id)
        {
            var suspect = await GetAccessibleSuspects()
                .FirstOrDefaultAsync(s => s.Id == id);

            if (suspect == null)
                return NotFound();

            return Conflict(new
            {
                message = "Deletion is not permitted. Suspect records must be retained for investigation history and accountability."
            });
        }

        // Download the suspect's photograph.
        [HttpGet("{id:int}/photo")]
        public async Task<IActionResult> DownloadIDPhoto(int id)
        {
            var suspect = await GetAccessibleSuspects()
                .FirstOrDefaultAsync(s => s.Id == id);

            if (suspect == null)
                return NotFound();

            if (string.IsNullOrWhiteSpace(suspect.IDPhotoFilePath))
                return NotFound();

            return DownloadStoredFile(
                suspect.IDPhotoFilePath,
                suspect.IDPhotoFileName);
        }

        // Download the suspect's identity document.
        [HttpGet("{id:int}/id-copy")]
        public async Task<IActionResult> DownloadIDCopy(int id)
        {
            var suspect = await GetAccessibleSuspects()
                .FirstOrDefaultAsync(s => s.Id == id);

            if (suspect == null)
                return NotFound();

            if (string.IsNullOrWhiteSpace(suspect.IDCopyFilePath))
                return NotFound();

            return DownloadStoredFile(
                suspect.IDCopyFilePath,
                suspect.IDCopyFileName);
        }

        // Validate uploaded files.
        private static string? ValidateFile(
            IFormFile? file,
            string[] allowedExtensions,
            string description)
        {
            if (file == null || file.Length == 0)
                return null;

            var extension = Path.GetExtension(file.FileName)
                .ToLowerInvariant();

            if (!allowedExtensions.Contains(extension))
            {
                return description == "photograph"
                    ? "The photograph must be JPG, JPEG or PNG."
                    : "The ID copy must be JPG, JPEG, PNG or PDF.";
            }

            if (file.Length > MaxFileSize)
                return $"The {description} cannot exceed 10 MB.";

            return null;
        }

        // Save a new file in the API's private storage folder.
        private async Task<(string OriginalName, string RelativePath)>
            SaveFileAsync(IFormFile file)
        {
            var uploadFolder = Path.Combine(
                _environment.ContentRootPath,
                "App_Data",
                "SuspectDocuments");

            Directory.CreateDirectory(uploadFolder);

            var extension = Path.GetExtension(file.FileName)
                .ToLowerInvariant();

            var storedFileName = $"{Guid.NewGuid()}{extension}";
            var fullPath = Path.Combine(uploadFolder, storedFileName);

            await using (var stream = new FileStream(
                fullPath, FileMode.CreateNew))
            {
                await file.CopyToAsync(stream);
            }

            return (
                Path.GetFileName(file.FileName),
                Path.Combine(
                    "App_Data",
                    "SuspectDocuments",
                    storedFileName));
        }

        // Resolve both new API files and older MVC-stored files.
        private IActionResult DownloadStoredFile(
            string relativePath,
            string? originalFileName)
        {
            var safeFileName = Path.GetFileName(relativePath);

            if (string.IsNullOrWhiteSpace(safeFileName))
                return NotFound();

            var apiPath = Path.Combine(
                _environment.ContentRootPath,
                "App_Data",
                "SuspectDocuments",
                safeFileName);

            // Older records were stored in the MVC project's folder.
            var mvcPath = Path.GetFullPath(Path.Combine(
                _environment.ContentRootPath,
                "..",
                "PoliceInvestigationMVC",
                "App_Data",
                "SuspectDocuments",
                safeFileName));

            var fullPath = System.IO.File.Exists(apiPath)
                ? apiPath
                : mvcPath;

            if (!System.IO.File.Exists(fullPath))
                return NotFound();

            return PhysicalFile(
                fullPath,
                "application/octet-stream",
                Path.GetFileName(
                    string.IsNullOrWhiteSpace(originalFileName)
                        ? safeFileName
                        : originalFileName));
        }
    }
}