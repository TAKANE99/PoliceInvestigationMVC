using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using PoliceInvestigationMVC.ApiServices;
using PoliceInvestigationMVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using System.Net;

namespace PoliceInvestigationMVC.Controllers
{
    [Authorize(Roles = "Administrator")]
    public class PoliceOfficersController : Controller
    {
        private readonly ApiCommunicationService _apiService;

        public PoliceOfficersController(ApiCommunicationService apiService)
        {
            _apiService = apiService;
        }

        // Displays all officers, optionally filtered by station.
        public async Task<IActionResult> Index(int? stationId)
        {
            var officers =
                await _apiService.GetPoliceOfficersForManagementAsync(stationId);

            ViewBag.StationId = stationId;

            if (stationId.HasValue)
            {
                var stations = await _apiService.GetPoliceStationsAsync();

                ViewBag.StationName = stations
                    .FirstOrDefault(s => s.Id == stationId.Value)?.Name;
            }

            return View(officers);
        }

        // Displays one officer's details.
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var officer =
                await _apiService.GetPoliceOfficerByIdAsync(id.Value);

            if (officer == null)
            {
                return NotFound();
            }

            return View(officer);
        }

        // Displays the registration form.
        public async Task<IActionResult> Create()
        {
            var officer = new PoliceOfficerViewModel
            {
                EmploymentStatus = "Active"
            };

            await PopulateStationsAsync();

            return View(officer);
        }

        // Registers a new officer and receives their login details.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PoliceOfficerViewModel officer)
        {
            if (ModelState.IsValid)
            {
                var result =
                    await _apiService.CreatePoliceOfficerAsync(officer);

                if (result.Success && result.Officer != null)
                {
                    TempData["CreatedOfficerName"] = result.Officer.Name;
                    TempData["CreatedOfficerEmail"] = result.Officer.Email;
                    TempData["CreatedOfficerRole"] = result.Officer.Role;
                    TempData["CreatedOfficerServiceNumber"] =
                        result.Officer.ServiceNumber;

                    TempData["CreatedOfficerPassword"] =
                        result.Officer.TemporaryPassword;

                    TempData["OfficerCreatedMessage"] =
                        result.Officer.Message;

                    return RedirectToAction(nameof(Index));
                }

                ModelState.AddModelError(
                    string.Empty,
                    result.ErrorMessage ?? "Unable to register the officer.");
            }

            await PopulateStationsAsync(officer.StationId);

            return View(officer);
        }

        // Displays the edit form.
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var officer =
                await _apiService.GetPoliceOfficerByIdAsync(id.Value);

            if (officer == null)
            {
                return NotFound();
            }

            await PopulateStationsAsync(officer.StationId);

            return View(officer);
        }

        // Updates officer information through the API.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int? id,
            PoliceOfficerViewModel officer)
        {
            if (id != officer.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                var result =
                    await _apiService.UpdatePoliceOfficerAsync(
                        officer.Id, officer);

                if (result.Success)
                {
                    return RedirectToAction(nameof(Index));
                }

                if (result.StatusCode == HttpStatusCode.NotFound)
                {
                    return NotFound();
                }

                ModelState.AddModelError(
                    string.Empty,
                    result.ErrorMessage ?? "Unable to update the officer.");
            }

            await PopulateStationsAsync(officer.StationId);

            return View(officer);
        }

        // Displays an officer before deletion.
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var officer =
                await _apiService.GetPoliceOfficerByIdAsync(id.Value);

            if (officer == null)
            {
                return NotFound();
            }

            return View(officer);
        }

        // Deletes an officer through the API.
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var officer =
                await _apiService.GetPoliceOfficerByIdAsync(id.Value);

            if (officer == null)
            {
                return NotFound();
            }

            var result =
                await _apiService.DeletePoliceOfficerAsync(id.Value);

            if (result.Success)
            {
                return RedirectToAction(nameof(Index));
            }

            if (result.StatusCode == HttpStatusCode.NotFound)
            {
                return NotFound();
            }

            ViewBag.DeleteError = result.ErrorMessage;

            return View("Delete", officer);
        }

        // Loads police stations for the Create and Edit dropdowns.
        private async Task PopulateStationsAsync(int? selectedStationId = null)
        {
            var stations = await _apiService.GetPoliceStationsAsync();

            ViewData["StationId"] = new SelectList(
                stations,
                "Id",
                "Name",
                selectedStationId);
        }
    }
}