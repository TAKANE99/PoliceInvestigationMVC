using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using PoliceInvestigationMVC.ApiServices;
using PoliceInvestigationMVC.API.DTOs;
using PoliceInvestigationMVC.Models;
using System.Net;

namespace PoliceInvestigationMVC.Controllers
{
    [Authorize(Roles = "Administrator,PoliceOfficer")]
    public class InvestigationSuspectsController : Controller
    {
        private readonly ApiCommunicationService _apiService;

        public InvestigationSuspectsController(
            ApiCommunicationService apiService)
        {
            _apiService = apiService;
        }

        // Converts the API DTO into the MVC model used by the views.
        private static InvestigationSuspect MapToModel(
            InvestigationSuspectDto dto)
        {
            return new InvestigationSuspect
            {
                Id = dto.Id,
                InvestigationId = dto.InvestigationId,
                Investigation = new Investigation
                {
                    Id = dto.InvestigationId,
                    CaseNumber = dto.CaseNumber ?? "Not available"
                },
                FullName = dto.FullName,
                IDNumber = dto.IDNumber,
                ContactNumber = dto.ContactNumber,
                PhysicalDescription = dto.PhysicalDescription,
                IdentificationStatus = dto.IdentificationStatus,
                ArrestStatus = dto.ArrestStatus,
                IdentificationMethod = dto.IdentificationMethod,
                Notes = dto.Notes,
                DateRecorded = dto.DateRecorded,
                IDPhotoFileName = dto.IDPhotoFileName,
                IDCopyFileName = dto.IDCopyFileName
            };
        }

        // Displays suspects returned by the API.
        public async Task<IActionResult> Index(string? searchString)
        {
            try
            {
                var suspects = await _apiService
                    .GetInvestigationSuspectsAsync(searchString);

                ViewData["CurrentFilter"] = searchString;

                return View(suspects.Select(MapToModel).ToList());
            }
            catch (HttpRequestException ex)
                when (ex.StatusCode == HttpStatusCode.Forbidden)
            {
                return View("AccessDenied");
            }
        }

        // Displays suspects linked to a specific investigation.
        public async Task<IActionResult> ByInvestigation(
            int investigationId)
        {
            try
            {
                var investigation = await _apiService
                    .GetInvestigationByIdAsync(investigationId);

                if (investigation == null)
                    return NotFound();

                var suspects = await _apiService
                    .GetSuspectsByInvestigationAsync(investigationId);

                ViewBag.CaseNumber = investigation.CaseNumber;
                ViewBag.InvestigationId = investigationId;

                return View(suspects.Select(MapToModel).ToList());
            }
            catch (HttpRequestException ex)
                when (ex.StatusCode == HttpStatusCode.Forbidden)
            {
                return View("AccessDenied");
            }
        }

        // Displays details of one suspect.
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            try
            {
                var suspect = await _apiService
                    .GetInvestigationSuspectByIdAsync(id.Value);

                if (suspect == null)
                    return NotFound();

                return View(MapToModel(suspect));
            }
            catch (HttpRequestException ex)
                when (ex.StatusCode == HttpStatusCode.Forbidden)
            {
                return View("AccessDenied");
            }
        }

        // Loads the suspect registration form.
        [Authorize(Roles = "PoliceOfficer")]
        public async Task<IActionResult> Create(int? investigationId)
        {
            try
            {
                await PopulateInvestigationsAsync(investigationId);

                return View(new InvestigationSuspect());
            }
            catch (HttpRequestException ex)
                when (ex.StatusCode == HttpStatusCode.Forbidden)
            {
                return View("AccessDenied");
            }
        }

        // Registers a new suspect through the API.
        [Authorize(Roles = "PoliceOfficer")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            InvestigationSuspect suspect,
            IFormFile? idPhoto,
            IFormFile? idCopy)
        {
            ValidateUploadedFiles(idPhoto, idCopy);

            if (!ModelState.IsValid)
            {
                await PopulateInvestigationsAsync(
                    suspect.InvestigationId);

                return View(suspect);
            }

            var dto = new CreateInvestigationSuspectDto
            {
                InvestigationId = suspect.InvestigationId,
                FullName = suspect.FullName,
                IDNumber = suspect.IDNumber,
                ContactNumber = suspect.ContactNumber,
                PhysicalDescription = suspect.PhysicalDescription,
                IdentificationStatus = suspect.IdentificationStatus,
                ArrestStatus = suspect.ArrestStatus,
                IdentificationMethod = suspect.IdentificationMethod,
                Notes = suspect.Notes,
                IDPhoto = idPhoto,
                IDCopy = idCopy
            };

            try
            {
                var result = await _apiService
                    .CreateInvestigationSuspectAsync(dto);

                if (result == null)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "The suspect could not be registered.");

                    await PopulateInvestigationsAsync(
                        suspect.InvestigationId);

                    return View(suspect);
                }

                TempData["SuccessMessage"] =
                    "Suspect successfully registered.";

                return RedirectToAction(nameof(Index));
            }
            catch (HttpRequestException ex)
                when (ex.StatusCode == HttpStatusCode.Forbidden)
            {
                return View("AccessDenied");
            }
            catch (HttpRequestException)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "The API could not register the suspect. Please check the information and try again.");

                await PopulateInvestigationsAsync(
                    suspect.InvestigationId);

                return View(suspect);
            }
        }

        // Loads an existing suspect for editing.
        [Authorize(Roles = "PoliceOfficer")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            try
            {
                var dto = await _apiService
                    .GetInvestigationSuspectByIdAsync(id.Value);

                if (dto == null)
                    return NotFound();

                var suspect = MapToModel(dto);

                await PopulateInvestigationsAsync(
                    suspect.InvestigationId);

                return View(suspect);
            }
            catch (HttpRequestException ex)
                when (ex.StatusCode == HttpStatusCode.Forbidden)
            {
                return View("AccessDenied");
            }
        }

        // Updates an existing suspect through the API.
        [Authorize(Roles = "PoliceOfficer")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            InvestigationSuspect suspect,
            IFormFile? idPhoto,
            IFormFile? idCopy)
        {
            if (id != suspect.Id)
                return NotFound();

            ValidateUploadedFiles(idPhoto, idCopy);

            InvestigationSuspectDto? existing;

            try
            {
                existing = await _apiService
                    .GetInvestigationSuspectByIdAsync(id);
            }
            catch (HttpRequestException ex)
                when (ex.StatusCode == HttpStatusCode.Forbidden)
            {
                return View("AccessDenied");
            }

            if (existing == null)
                return NotFound();

            // Preserve the original investigation and uploaded documents.
            suspect.InvestigationId = existing.InvestigationId;
            suspect.IDPhotoFileName = existing.IDPhotoFileName;
            suspect.IDCopyFileName = existing.IDCopyFileName;

            ModelState.Remove(nameof(InvestigationSuspect.InvestigationId));

            if (!ModelState.IsValid)
            {
                await PopulateInvestigationsAsync(
                    suspect.InvestigationId);

                return View(suspect);
            }

            var dto = new UpdateInvestigationSuspectDto
            {
                FullName = suspect.FullName,
                IDNumber = suspect.IDNumber,
                ContactNumber = suspect.ContactNumber,
                PhysicalDescription = suspect.PhysicalDescription,
                IdentificationStatus = suspect.IdentificationStatus,
                ArrestStatus = suspect.ArrestStatus,
                IdentificationMethod = suspect.IdentificationMethod,
                Notes = suspect.Notes,
                IDPhoto = idPhoto,
                IDCopy = idCopy
            };

            try
            {
                var updated = await _apiService
                    .UpdateInvestigationSuspectAsync(id, dto);

                if (updated == null)
                    return NotFound();

                TempData["SuccessMessage"] =
                    "Suspect information successfully updated.";

                return RedirectToAction(nameof(Index));
            }
            catch (HttpRequestException ex)
                when (ex.StatusCode == HttpStatusCode.Forbidden)
            {
                return View("AccessDenied");
            }
            catch (HttpRequestException)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "The API could not update the suspect. Please try again.");

                await PopulateInvestigationsAsync(
                    suspect.InvestigationId);

                return View(suspect);
            }
        }

        // Deletion remains prohibited.
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            try
            {
                var suspect = await _apiService
                    .GetInvestigationSuspectByIdAsync(id.Value);

                if (suspect == null)
                    return NotFound();

                TempData["ErrorMessage"] =
                    "Deletion is not permitted. Suspect records must be retained for investigation history and accountability.";

                return RedirectToAction(nameof(Index));
            }
            catch (HttpRequestException ex)
                when (ex.StatusCode == HttpStatusCode.Forbidden)
            {
                return View("AccessDenied");
            }
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(int id)
        {
            TempData["ErrorMessage"] =
                "Deletion is not permitted. Suspect records must be retained for investigation history and accountability.";

            return RedirectToAction(nameof(Index));
        }

        // Loads investigation options from the API.
        private async Task PopulateInvestigationsAsync(
            int? selectedId = null)
        {
            var investigations = await _apiService
                .GetSuspectInvestigationDropdownAsync();

            ViewData["InvestigationId"] = new SelectList(
                investigations,
                "Id",
                "CaseNumber",
                selectedId);
        }

        // Validates uploaded files before sending them to the API.
        private void ValidateUploadedFiles(
            IFormFile? idPhoto,
            IFormFile? idCopy)
        {
            var photoExtensions = new[]
            {
                ".jpg", ".jpeg", ".png"
            };

            var documentExtensions = new[]
            {
                ".jpg", ".jpeg", ".png", ".pdf"
            };

            const long maxFileSize = 10 * 1024 * 1024;

            if (idPhoto != null && idPhoto.Length > 0)
            {
                var extension = Path.GetExtension(idPhoto.FileName)
                    .ToLowerInvariant();

                if (!photoExtensions.Contains(extension))
                {
                    ModelState.AddModelError(
                        "idPhoto",
                        "The photograph must be JPG, JPEG or PNG.");
                }
                else if (idPhoto.Length > maxFileSize)
                {
                    ModelState.AddModelError(
                        "idPhoto",
                        "The photograph cannot exceed 10 MB.");
                }
            }

            if (idCopy != null && idCopy.Length > 0)
            {
                var extension = Path.GetExtension(idCopy.FileName)
                    .ToLowerInvariant();

                if (!documentExtensions.Contains(extension))
                {
                    ModelState.AddModelError(
                        "idCopy",
                        "The ID copy must be JPG, JPEG, PNG or PDF.");
                }
                else if (idCopy.Length > maxFileSize)
                {
                    ModelState.AddModelError(
                        "idCopy",
                        "The ID copy cannot exceed 10 MB.");
                }
            }
        }

        // Downloads the suspect photograph through the API.
        [HttpGet]
        public async Task<IActionResult> DownloadIDPhoto(int id)
        {
            try
            {
                var suspect = await _apiService
                    .GetInvestigationSuspectByIdAsync(id);

                if (suspect == null ||
                    string.IsNullOrEmpty(suspect.IDPhotoFileName))
                {
                    return NotFound();
                }

                var fileBytes = await _apiService
                    .DownloadSuspectPhotoAsync(id);

                if (fileBytes == null || fileBytes.Length == 0)
                    return NotFound();

                return File(
                    fileBytes,
                    "application/octet-stream",
                    Path.GetFileName(suspect.IDPhotoFileName));
            }
            catch (HttpRequestException ex)
                when (ex.StatusCode == HttpStatusCode.Forbidden)
            {
                return View("AccessDenied");
            }
        }

        // Downloads the suspect's identity document through the API.
        [HttpGet]
        public async Task<IActionResult> DownloadIDCopy(int id)
        {
            try
            {
                var suspect = await _apiService
                    .GetInvestigationSuspectByIdAsync(id);

                if (suspect == null ||
                    string.IsNullOrEmpty(suspect.IDCopyFileName))
                {
                    return NotFound();
                }

                var fileBytes = await _apiService
                    .DownloadSuspectIDCopyAsync(id);

                if (fileBytes == null || fileBytes.Length == 0)
                    return NotFound();

                return File(
                    fileBytes,
                    "application/octet-stream",
                    Path.GetFileName(suspect.IDCopyFileName));
            }
            catch (HttpRequestException ex)
                when (ex.StatusCode == HttpStatusCode.Forbidden)
            {
                return View("AccessDenied");
            }
        }
    }
}