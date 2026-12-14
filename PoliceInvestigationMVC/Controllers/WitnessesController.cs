using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using PoliceInvestigationMVC.API.DTOs;
using PoliceInvestigationMVC.ApiServices;
using PoliceInvestigationMVC.Models;
using System.Net;

namespace PoliceInvestigationMVC.Controllers
{
    [Authorize(Roles = "Administrator,PoliceOfficer")]
    public class WitnessesController : Controller
    {
        private readonly ApiCommunicationService _apiService;

        public WitnessesController(ApiCommunicationService apiService)
        {
            _apiService = apiService;
        }

        // Convert the API DTO into the existing MVC model.
        private static Witness MapWitness(WitnessDto dto)
        {
            return new Witness
            {
                Id = dto.Id,
                Name = dto.Name,
                ContactInformation = dto.ContactInformation,
                Statement = dto.Statement,
                StatementDate = dto.StatementDate,
                InvestigationId = dto.InvestigationId,
                Investigation = new Investigation
                {
                    Id = dto.InvestigationId,
                    CaseNumber = dto.CaseNumber ?? "Not available"
                }
            };
        }

        // Load investigation dropdown options through the API.
        private async Task PopulateInvestigationsAsync(int? selectedId = null)
        {
            var investigations =
                await _apiService.GetWitnessInvestigationDropdownAsync();

            ViewData["InvestigationId"] = new SelectList(
                investigations,
                "Id",
                "CaseNumber",
                selectedId);
        }

        // Display witnesses accessible to the logged-in user.
        // GET: Witnesses
        public async Task<IActionResult> Index(string? searchString)
        {
            try
            {
                var witnessDtos =
                    await _apiService.GetWitnessesAsync(searchString);

                var witnesses = witnessDtos
                    .Select(MapWitness)
                    .ToList();

                ViewData["CurrentFilter"] = searchString;

                return View(witnesses);
            }
            catch (HttpRequestException ex)
                when (ex.StatusCode == HttpStatusCode.Forbidden)
            {
                return Forbid();
            }
        }

        // Display witnesses linked to a selected investigation.
        // GET: Witnesses/ByInvestigation/5
        public async Task<IActionResult> ByInvestigation(int investigationId)
        {
            try
            {
                var witnessDtos =
                    await _apiService.GetWitnessesByInvestigationAsync(
                        investigationId);

                var witnesses = witnessDtos
                    .Select(MapWitness)
                    .ToList();

                ViewBag.CaseNumber = witnesses.FirstOrDefault()
                    ?.Investigation?.CaseNumber;

                if (string.IsNullOrWhiteSpace(ViewBag.CaseNumber as string))
                {
                    var investigations =
                        await _apiService.GetWitnessInvestigationDropdownAsync();

                    ViewBag.CaseNumber = investigations
                        .FirstOrDefault(i => i.Id == investigationId)
                        ?.CaseNumber ?? "Not available";
                }

                ViewBag.InvestigationId = investigationId;

                return View("ByInvestigation", witnesses);
            }
            catch (HttpRequestException ex)
                when (ex.StatusCode == HttpStatusCode.Forbidden)
            {
                return Forbid();
            }
            catch (HttpRequestException ex)
                when (ex.StatusCode == HttpStatusCode.NotFound)
            {
                return NotFound();
            }
        }

        // Display one witness record.
        // GET: Witnesses/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            try
            {
                var dto = await _apiService.GetWitnessByIdAsync(id.Value);

                if (dto == null)
                    return NotFound();

                return View(MapWitness(dto));
            }
            catch (HttpRequestException ex)
                when (ex.StatusCode == HttpStatusCode.Forbidden)
            {
                return Forbid();
            }
        }

        // Display the witness registration form.
        // GET: Witnesses/Create
        [Authorize(Roles = "PoliceOfficer")]
        public async Task<IActionResult> Create()
        {
            try
            {
                await PopulateInvestigationsAsync();
                return View();
            }
            catch (HttpRequestException ex)
                when (ex.StatusCode == HttpStatusCode.Forbidden)
            {
                return Forbid();
            }
        }

        // Register a new witness through the API.
        // POST: Witnesses/Create
        [Authorize(Roles = "PoliceOfficer")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Name,ContactInformation,Statement,StatementDate,InvestigationId")]
            Witness witness)
        {
            // The API sets the statement date automatically.
            witness.StatementDate = DateTime.Today;
            ModelState.Remove(nameof(Witness.StatementDate));

            if (!ModelState.IsValid)
            {
                await PopulateInvestigationsAsync(witness.InvestigationId);
                return View(witness);
            }

            try
            {
                var dto = new CreateWitnessDto
                {
                    Name = witness.Name,
                    ContactInformation = witness.ContactInformation,
                    Statement = witness.Statement,
                    InvestigationId = witness.InvestigationId
                };

                var result = await _apiService.CreateWitnessAsync(dto);

                if (result == null)
                {
                    ModelState.AddModelError(
                        "",
                        "The witness could not be registered.");

                    await PopulateInvestigationsAsync(witness.InvestigationId);
                    return View(witness);
                }

                TempData["SuccessMessage"] =
                    "Witness registered successfully.";

                return RedirectToAction(nameof(Index));
            }
            catch (HttpRequestException ex)
                when (ex.StatusCode == HttpStatusCode.Forbidden)
            {
                return Forbid();
            }
            catch (HttpRequestException ex)
                when (ex.StatusCode == HttpStatusCode.BadRequest)
            {
                ModelState.AddModelError(
                    "",
                    "The witness details are invalid or the selected investigation is unavailable.");

                await PopulateInvestigationsAsync(witness.InvestigationId);
                return View(witness);
            }
        }

        // Display the witness edit form.
        // GET: Witnesses/Edit/5
        [Authorize(Roles = "PoliceOfficer")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            try
            {
                var dto = await _apiService.GetWitnessByIdAsync(id.Value);

                if (dto == null)
                    return NotFound();

                var witness = MapWitness(dto);

                await PopulateInvestigationsAsync(witness.InvestigationId);

                return View(witness);
            }
            catch (HttpRequestException ex)
                when (ex.StatusCode == HttpStatusCode.Forbidden)
            {
                return Forbid();
            }
        }

        // Update an existing witness through the API.
        // POST: Witnesses/Edit/5
        [Authorize(Roles = "PoliceOfficer")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Id,Name,ContactInformation,Statement,StatementDate")]
            Witness witness)
        {
            if (id != witness.Id)
                return NotFound();

            if (!ModelState.IsValid)
            {
                var existingDto =
                    await _apiService.GetWitnessByIdAsync(id);

                if (existingDto == null)
                    return NotFound();

                witness.InvestigationId = existingDto.InvestigationId;

                await PopulateInvestigationsAsync(witness.InvestigationId);
                return View(witness);
            }

            try
            {
                var existing =
                    await _apiService.GetWitnessByIdAsync(id);

                if (existing == null)
                    return NotFound();

                var dto = new UpdateWitnessDto
                {
                    Name = witness.Name,
                    ContactInformation = witness.ContactInformation,
                    Statement = witness.Statement,
                    StatementDate = witness.StatementDate
                };

                var updated =
                    await _apiService.UpdateWitnessAsync(id, dto);

                if (!updated)
                    return NotFound();

                TempData["SuccessMessage"] =
                    "Witness details updated successfully.";

                return RedirectToAction(nameof(Index));
            }
            catch (HttpRequestException ex)
                when (ex.StatusCode == HttpStatusCode.Forbidden)
            {
                return Forbid();
            }
            catch (HttpRequestException ex)
                when (ex.StatusCode == HttpStatusCode.BadRequest)
            {
                ModelState.AddModelError(
                    "",
                    "The witness details could not be updated.");

                var existing =
                    await _apiService.GetWitnessByIdAsync(id);

                if (existing == null)
                    return NotFound();

                witness.InvestigationId = existing.InvestigationId;

                await PopulateInvestigationsAsync(witness.InvestigationId);
                return View(witness);
            }
        }

        // Witness deletion is prohibited.
        // GET: Witnesses/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            try
            {
                var witness =
                    await _apiService.GetWitnessByIdAsync(id.Value);

                if (witness == null)
                    return NotFound();

                TempData["ErrorMessage"] =
                    "Deletion is not permitted. Witness records must be retained for investigation purposes.";

                return RedirectToAction(nameof(Index));
            }
            catch (HttpRequestException ex)
                when (ex.StatusCode == HttpStatusCode.Forbidden)
            {
                return Forbid();
            }
        }

        // Prevent deletion of witness records.
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(int? id)
        {
            return Forbid();
        }
    }
}