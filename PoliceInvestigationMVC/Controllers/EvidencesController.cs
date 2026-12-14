using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using PoliceInvestigationMVC.ApiServices;
using PoliceInvestigationMVC.API.DTOs;
using PoliceInvestigationMVC.Models;
using System.Net;

namespace PoliceInvestigationMVC.Controllers
{
    [Authorize]
    public class EvidencesController : Controller
    {
        private readonly ApiCommunicationService _api;

        public EvidencesController(ApiCommunicationService api)
        {
            _api = api;
        }

        // Converts the API response into the model used by the existing views.
        private static Evidence ToEvidenceModel(EvidenceDto dto)
        {
            return new Evidence
            {
                Id = dto.Id,
                EvidenceReference = dto.EvidenceReference,
                Description = dto.Description,
                EvidenceType = dto.EvidenceType,
                DateCollected = dto.DateCollected,
                CollectedById = dto.CollectedById,
                CollectedBy = dto.CollectedById.HasValue
                    ? new PoliceOfficer
                    {
                        Id = dto.CollectedById.Value,
                        Name = dto.CollectedByName ?? "Not assigned"
                    }
                    : null,
                StorageLocation = dto.StorageLocation,
                ChainOfCustody = dto.ChainOfCustody,
                InvestigationId = dto.InvestigationId,
                Investigation = dto.CaseNumber != null
                    ? new Investigation
                    {
                        Id = dto.InvestigationId,
                        CaseNumber = dto.CaseNumber
                    }
                    : null,

                // Do not expose the physical server path to MVC.
                // A non-empty marker lets the existing views show the
                // legacy single-file download link.
                FileName = dto.FileName,
                FilePath = string.IsNullOrWhiteSpace(dto.FileName)
                    ? null
                    : "available",

                EvidenceFiles = dto.EvidenceFiles.Select(file =>
                    new EvidenceFile
                    {
                        Id = file.Id,
                        EvidenceId = file.EvidenceId,
                        FileName = file.FileName,
                        DateUploaded = file.DateUploaded
                    }).ToList()
            };
        }

        // Loads investigation and collecting-officer dropdowns.
        private async Task PopulateDropdownsAsync(
            int? investigationId = null,
            int? collectedById = null)
        {
            var investigations = await _api.GetInvestigationsAsync();

            ViewData["InvestigationId"] = new SelectList(
                investigations,
                "Id",
                "CaseNumber",
                investigationId);

            var officers = await _api.GetPoliceOfficersAsync();

            ViewData["CollectedById"] = new SelectList(
                officers,
                "Id",
                "Name",
                collectedById);
        }

        // GET: Evidences
        public async Task<IActionResult> Index()
        {
            var records = await _api.GetEvidencesAsync();

            return View(records.Select(ToEvidenceModel).ToList());
        }

        // GET: Evidences/ByInvestigation/5
        public async Task<IActionResult> ByInvestigation(int investigationId)
        {
            var investigations = await _api.GetInvestigationsAsync();

            var investigation = investigations.FirstOrDefault(
                i => i.Id == investigationId);

            // For administrators, retrieve the investigation through
            // the existing investigation API if it is not in their list.
            var records = await _api.GetEvidenceByInvestigationAsync(
                investigationId);

            if (!records.Any() && investigation == null)
            {
                // An empty evidence list does not necessarily mean that
                // the investigation is missing, so do not return NotFound.
                // The API has already checked access to this investigation.
            }

            ViewBag.CaseNumber = records.FirstOrDefault()?.CaseNumber
                ?? investigation?.CaseNumber
                ?? "Selected Investigation";

            ViewBag.InvestigationId = investigationId;

            return View("ByInvestigation",
                records.Select(ToEvidenceModel).ToList());
        }

        // Retrieves evidence details through the API.
        // The API enforces access permissions for each evidence record.
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            try
            {
                var dto = await _api.GetEvidenceByIdAsync(id.Value);

                if (dto == null)
                {
                    return NotFound();
                }

                var evidence = ToEvidenceModel(dto);

                return View(evidence);
            }
            catch (HttpRequestException ex)
                when (ex.StatusCode == HttpStatusCode.Forbidden)
            {
                return View("AccessDenied");
            }
        }

        // GET: Evidences/Create
        [Authorize(Roles = "PoliceOfficer")]
        public async Task<IActionResult> Create(int? investigationId)
        {
            await PopulateDropdownsAsync(investigationId);

            return View(new Evidence
            {
                InvestigationId = investigationId ?? 0
            });
        }

        // POST: Evidences/Create
        [Authorize(Roles = "PoliceOfficer")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Description,EvidenceType,CollectedById,StorageLocation,ChainOfCustody,InvestigationId")]
            Evidence evidence,
            List<IFormFile> evidenceFiles)
        {
            // The API sets the collecting officer and collection date
            // from the authenticated user.
            ModelState.Remove(nameof(Evidence.CollectedById));
            ModelState.Remove(nameof(Evidence.DateCollected));
            ModelState.Remove(nameof(Evidence.EvidenceReference));

            if (!ModelState.IsValid)
            {
                await PopulateDropdownsAsync(
                    evidence.InvestigationId,
                    evidence.CollectedById);

                return View(evidence);
            }

            var dto = new CreateEvidenceDto
            {
                Description = evidence.Description,
                EvidenceType = evidence.EvidenceType,
                StorageLocation = evidence.StorageLocation,
                ChainOfCustody = evidence.ChainOfCustody,
                InvestigationId = evidence.InvestigationId,
                EvidenceFiles = evidenceFiles ?? new List<IFormFile>()
            };

            await _api.CreateEvidenceAsync(dto);

            TempData["SuccessMessage"] =
                "Evidence registered successfully.";

            return RedirectToAction(nameof(Index));
        }

        // GET: Evidences/Edit/5
        [Authorize(Roles = "PoliceOfficer")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var dto = await _api.GetEvidenceByIdAsync(id.Value);

            if (dto == null)
                return NotFound();

            var evidence = ToEvidenceModel(dto);

            await PopulateDropdownsAsync(
                evidence.InvestigationId,
                evidence.CollectedById);

            return View(evidence);
        }

        // POST: Evidences/Edit/5
        [Authorize(Roles = "PoliceOfficer")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Id,Description,EvidenceType,DateCollected,StorageLocation,ChainOfCustody")]
            Evidence evidence,
            List<IFormFile> evidenceFiles)
        {
            if (id != evidence.Id)
                return NotFound();

            ModelState.Remove(nameof(Evidence.EvidenceReference));
            ModelState.Remove(nameof(Evidence.CollectedById));
            ModelState.Remove(nameof(Evidence.InvestigationId));
            ModelState.Remove(nameof(Evidence.Investigation));
            ModelState.Remove(nameof(Evidence.CollectedBy));

            if (!ModelState.IsValid)
            {
                var existingDto = await _api.GetEvidenceByIdAsync(id);

                if (existingDto == null)
                    return NotFound();

                var existingModel = ToEvidenceModel(existingDto);

                evidence.EvidenceReference = existingModel.EvidenceReference;
                evidence.InvestigationId = existingModel.InvestigationId;
                evidence.CollectedById = existingModel.CollectedById;
                evidence.EvidenceFiles = existingModel.EvidenceFiles;

                await PopulateDropdownsAsync(
                    evidence.InvestigationId,
                    evidence.CollectedById);

                return View(evidence);
            }

            var updateDto = new UpdateEvidenceDto
            {
                Id = evidence.Id,
                Description = evidence.Description,
                EvidenceType = evidence.EvidenceType,
                DateCollected = evidence.DateCollected,
                StorageLocation = evidence.StorageLocation,
                ChainOfCustody = evidence.ChainOfCustody,
                EvidenceFiles = evidenceFiles ?? new List<IFormFile>()
            };

            var updated = await _api.UpdateEvidenceAsync(id, updateDto);

            if (!updated)
                return NotFound();

            TempData["SuccessMessage"] =
                "Evidence updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // Evidence deletion is prohibited to preserve chain of custody.
        public IActionResult Delete(int? id)
        {
            TempData["ErrorMessage"] =
                "Deletion is not permitted. Evidence records must be retained to preserve investigation history and chain of custody.";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(int? id)
        {
            TempData["ErrorMessage"] =
                "Deletion is not permitted. Evidence records must be retained to preserve investigation history and chain of custody.";

            return RedirectToAction(nameof(Index));
        }

        // Download the legacy single evidence file through the API.
        public async Task<IActionResult> Download(int id)
        {
            var file = await _api.DownloadEvidenceAsync(id);

            if (file == null)
                return NotFound();

            return File(
                file.Value.Content,
                file.Value.ContentType,
                file.Value.FileName);
        }

        // Download an individual evidence attachment through the API.
        public async Task<IActionResult> DownloadAttachment(int fileId)
        {
            var file = await _api.DownloadEvidenceAttachmentAsync(fileId);

            if (file == null)
                return NotFound();

            return File(
                file.Value.Content,
                file.Value.ContentType,
                file.Value.FileName);
        }
    }
}