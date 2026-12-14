using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoliceInvestigationMVC.API.DTOs;
using PoliceInvestigationMVC.Data;
using PoliceInvestigationMVC.Models;
using System.Security.Claims;

namespace PoliceInvestigationMVC.API.Controllers
{
    [Authorize(Roles = "Administrator,PoliceOfficer")]
    [ApiController]
    [Route("api/[controller]")]
    public class EvidencesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;
        private readonly IConfiguration _configuration;

        private static readonly string[] AllowedExtensions =
        {
            ".jpg", ".jpeg", ".png",
            ".mp4", ".mov", ".avi",
            ".pdf", ".doc", ".docx"
        };

        private const long MaxFileSize = 10 * 1024 * 1024;

        public EvidencesController(
            ApplicationDbContext context,
            IWebHostEnvironment environment,
            IConfiguration configuration)
        {
            _context = context;
            _environment = environment;
            _configuration = configuration;
        }

        private async Task<PoliceOfficer?> GetLoggedInOfficerAsync()
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrWhiteSpace(userId))
                return null;

            return await _context.PoliceOfficers
                .FirstOrDefaultAsync(o => o.ApplicationUserId == userId);
        }

        private string GetUploadFolder()
        {
            var configuredPath = _configuration[
                "EvidenceStorage:RootPath"];

            if (!string.IsNullOrWhiteSpace(configuredPath))
            {
                return Path.IsPathRooted(configuredPath)
                    ? configuredPath
                    : Path.GetFullPath(Path.Combine(
                        _environment.ContentRootPath,
                        configuredPath));
            }

            // Default to the existing MVC evidence upload folder.
            return Path.GetFullPath(Path.Combine(
                _environment.ContentRootPath,
                "..",
                "PoliceInvestigationMVC",
                "App_Data",
                "EvidenceUploads"));
        }

        private async Task<bool> CanAccessEvidenceAsync(Evidence evidence)
        {
            if (User.IsInRole("Administrator"))
                return true;

            var officer = await GetLoggedInOfficerAsync();

            return officer != null &&
                   evidence.Investigation?.InvestigatingOfficerId == officer.Id;
        }

        private static EvidenceDto ToDto(Evidence evidence)
        {
            return new EvidenceDto
            {
                Id = evidence.Id,
                EvidenceReference = evidence.EvidenceReference,
                Description = evidence.Description,
                EvidenceType = evidence.EvidenceType,
                DateCollected = evidence.DateCollected,
                CollectedById = evidence.CollectedById,
                CollectedByName = evidence.CollectedBy?.Name,
                StorageLocation = evidence.StorageLocation,
                ChainOfCustody = evidence.ChainOfCustody,
                InvestigationId = evidence.InvestigationId,
                CaseNumber = evidence.Investigation?.CaseNumber,
                FileName = evidence.FileName,
                EvidenceFiles = evidence.EvidenceFiles
                    .Select(file => new EvidenceFileDto
                    {
                        Id = file.Id,
                        EvidenceId = file.EvidenceId,
                        FileName = file.FileName,
                        DateUploaded = file.DateUploaded
                    }).ToList()
            };
        }

        private async Task<string> GenerateEvidenceReferenceAsync(int year)
        {
            string prefix = $"EVD-{year}-";

            var references = await _context.EvidenceRecords
                .Where(e => e.EvidenceReference.StartsWith(prefix))
                .Select(e => e.EvidenceReference)
                .ToListAsync();

            int highestNumber = references
                .Select(reference =>
                    int.TryParse(
                        reference.Substring(prefix.Length),
                        out int number) ? number : 0)
                .DefaultIfEmpty(0)
                .Max();

            return $"{prefix}{highestNumber + 1:D3}";
        }

        private static string? ValidateFiles(IEnumerable<IFormFile>? files)
        {
            if (files == null)
                return null;

            foreach (var file in files.Where(f => f.Length > 0))
            {
                var extension = Path.GetExtension(file.FileName)
                    .ToLowerInvariant();

                if (!AllowedExtensions.Contains(extension))
                {
                    return $"The file {Path.GetFileName(file.FileName)} has an unsupported format.";
                }

                if (file.Length > MaxFileSize)
                {
                    return $"The file {Path.GetFileName(file.FileName)} exceeds 10 MB.";
                }
            }

            return null;
        }

        private async Task SaveEvidenceFilesAsync(
            int evidenceId,
            IEnumerable<IFormFile>? files)
        {
            if (files == null)
                return;

            var uploadFolder = GetUploadFolder();
            Directory.CreateDirectory(uploadFolder);

            foreach (var file in files.Where(f => f.Length > 0))
            {
                var extension = Path.GetExtension(file.FileName)
                    .ToLowerInvariant();

                var storedFileName = $"{Guid.NewGuid()}{extension}";
                var fullPath = Path.Combine(uploadFolder, storedFileName);

                await using (var stream = new FileStream(
                    fullPath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                _context.EvidenceFiles.Add(new EvidenceFile
                {
                    EvidenceId = evidenceId,
                    FileName = Path.GetFileName(file.FileName),
                    FilePath = Path.Combine(
                        "App_Data",
                        "EvidenceUploads",
                        storedFileName),
                    DateUploaded = DateTime.Now
                });
            }
        }

        // GET: api/Evidences
        [HttpGet]
        public async Task<ActionResult<IEnumerable<EvidenceDto>>> GetEvidences()
        {
            var query = _context.EvidenceRecords
                .Include(e => e.Investigation)
                .Include(e => e.CollectedBy)
                .Include(e => e.EvidenceFiles)
                .AsQueryable();

            if (User.IsInRole("PoliceOfficer"))
            {
                var officer = await GetLoggedInOfficerAsync();

                if (officer == null)
                    return Forbid();

                query = query.Where(e =>
                    e.Investigation != null &&
                    e.Investigation.InvestigatingOfficerId == officer.Id);
            }

            var records = await query.ToListAsync();

            return Ok(records.Select(ToDto));
        }

        // GET: api/Evidences/by-investigation/5
        [HttpGet("by-investigation/{investigationId:int}")]
        public async Task<ActionResult<IEnumerable<EvidenceDto>>>
            GetEvidenceByInvestigation(int investigationId)
        {
            var investigation = await _context.Investigations
                .FirstOrDefaultAsync(i => i.Id == investigationId);

            if (investigation == null)
                return NotFound();

            if (User.IsInRole("PoliceOfficer"))
            {
                var officer = await GetLoggedInOfficerAsync();

                if (officer == null ||
                    investigation.InvestigatingOfficerId != officer.Id)
                    return Forbid();
            }

            var records = await _context.EvidenceRecords
                .Include(e => e.Investigation)
                .Include(e => e.CollectedBy)
                .Include(e => e.EvidenceFiles)
                .Where(e => e.InvestigationId == investigationId)
                .ToListAsync();

            return Ok(records.Select(ToDto));
        }

        // GET: api/Evidences/5
        [HttpGet("{id:int}")]
        public async Task<ActionResult<EvidenceDto>> GetEvidence(int id)
        {
            var evidence = await _context.EvidenceRecords
                .Include(e => e.Investigation)
                .Include(e => e.CollectedBy)
                .Include(e => e.EvidenceFiles)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (evidence == null)
                return NotFound();

            if (!await CanAccessEvidenceAsync(evidence))
                return Forbid();

            return Ok(ToDto(evidence));
        }

        // POST: api/Evidences
        [HttpPost]
        [Authorize(Roles = "PoliceOfficer")]
        [Consumes("multipart/form-data")]
        public async Task<ActionResult<EvidenceDto>> CreateEvidence(
            [FromForm] CreateEvidenceDto dto)
        {
            var officer = await GetLoggedInOfficerAsync();

            if (officer == null)
                return Forbid();

            var investigation = await _context.Investigations
                .FirstOrDefaultAsync(i =>
                    i.Id == dto.InvestigationId &&
                    i.InvestigatingOfficerId == officer.Id);

            if (investigation == null)
                return Forbid();

            var fileError = ValidateFiles(dto.EvidenceFiles);

            if (fileError != null)
                return BadRequest(new { message = fileError });

            var evidence = new Evidence
            {
                Description = dto.Description,
                EvidenceType = dto.EvidenceType,
                StorageLocation = dto.StorageLocation,
                ChainOfCustody = dto.ChainOfCustody,
                InvestigationId = investigation.Id,
                CollectedById = officer.Id,
                DateCollected = DateTime.Now
            };

            evidence.EvidenceReference =
                await GenerateEvidenceReferenceAsync(
                    evidence.DateCollected.Value.Year);

            _context.EvidenceRecords.Add(evidence);
            await _context.SaveChangesAsync();

            await SaveEvidenceFilesAsync(
                evidence.Id, dto.EvidenceFiles);

            await _context.SaveChangesAsync();

            var created = await _context.EvidenceRecords
                .Include(e => e.Investigation)
                .Include(e => e.CollectedBy)
                .Include(e => e.EvidenceFiles)
                .FirstAsync(e => e.Id == evidence.Id);

            return CreatedAtAction(
                nameof(GetEvidence),
                new { id = evidence.Id },
                ToDto(created));
        }

        // PUT: api/Evidences/5
        [HttpPut("{id:int}")]
        [Authorize(Roles = "PoliceOfficer")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> UpdateEvidence(
            int id,
            [FromForm] UpdateEvidenceDto dto)
        {
            if (id != dto.Id)
                return BadRequest(new { message = "Evidence ID mismatch." });

            var officer = await GetLoggedInOfficerAsync();

            if (officer == null)
                return Forbid();

            var evidence = await _context.EvidenceRecords
                .Include(e => e.Investigation)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (evidence == null)
                return NotFound();

            if (evidence.Investigation?.InvestigatingOfficerId != officer.Id)
                return Forbid();

            var fileError = ValidateFiles(dto.EvidenceFiles);

            if (fileError != null)
                return BadRequest(new { message = fileError });

            evidence.Description = dto.Description;
            evidence.EvidenceType = dto.EvidenceType;
            evidence.DateCollected = dto.DateCollected;
            evidence.StorageLocation = dto.StorageLocation;
            evidence.ChainOfCustody = dto.ChainOfCustody;

            await SaveEvidenceFilesAsync(
                evidence.Id, dto.EvidenceFiles);

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // GET: api/Evidences/5/download
        [HttpGet("{id:int}/download")]
        public async Task<IActionResult> Download(int id)
        {
            var evidence = await _context.EvidenceRecords
                .Include(e => e.Investigation)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (evidence == null ||
                string.IsNullOrWhiteSpace(evidence.FilePath))
                return NotFound();

            if (!await CanAccessEvidenceAsync(evidence))
                return Forbid();

            var storedName = Path.GetFileName(evidence.FilePath);
            var fullPath = Path.Combine(GetUploadFolder(), storedName);

            if (!System.IO.File.Exists(fullPath))
                return NotFound();

            return PhysicalFile(
                fullPath,
                "application/octet-stream",
                evidence.FileName ?? "EvidenceFile");
        }

        // GET: api/Evidences/attachments/5/download
        [HttpGet("attachments/{fileId:int}/download")]
        public async Task<IActionResult> DownloadAttachment(int fileId)
        {
            var result = await _context.EvidenceFiles
                .Include(f => f.Evidence)
                    .ThenInclude(e => e!.Investigation)
                .FirstOrDefaultAsync(f => f.Id == fileId);

            if (result == null || result.Evidence == null)
                return NotFound();

            if (!await CanAccessEvidenceAsync(result.Evidence))
                return Forbid();

            var storedName = Path.GetFileName(result.FilePath);
            var fullPath = Path.Combine(GetUploadFolder(), storedName);

            if (!System.IO.File.Exists(fullPath))
                return NotFound();

            return PhysicalFile(
                fullPath,
                "application/octet-stream",
                result.FileName);
        }

        // DELETE is intentionally not implemented.
        // Evidence records must be retained for chain of custody.
    }
}