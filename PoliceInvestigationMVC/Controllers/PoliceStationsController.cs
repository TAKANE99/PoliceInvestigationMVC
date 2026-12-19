using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PoliceInvestigationMVC.ApiServices;
using PoliceInvestigationMVC.ViewModels;
using PoliceInvestigationMVC.Models;

namespace PoliceInvestigationMVC.Controllers
{
    [Authorize(Roles = "Administrator")]
    public class PoliceStationsController : Controller
    {
        private readonly ApiCommunicationService _apiService;

        public PoliceStationsController(ApiCommunicationService apiService)
        {
            _apiService = apiService;
        }

        public async Task<IActionResult> Index()
        {
            var stations = await _apiService.GetPoliceStationsAsync();

            return View(stations);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var policeStation =
                await _apiService.GetPoliceStationByIdAsync(id.Value);

            if (policeStation == null)
            {
                return NotFound();
            }

            return View(policeStation);
        }

        // GET: PoliceStations/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var policeStation =
                await _apiService.GetPoliceStationByIdAsync(id.Value);

            if (policeStation == null)
            {
                return NotFound();
            }

            return View(policeStation);
        }

        // POST: PoliceStations/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, PoliceStationViewModel model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var updated = await _apiService.UpdatePoliceStationAsync(id, model);

            if (!updated)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "The police station could not be updated. Please check the details and try again.");

                return View(model);
            }

            TempData["SuccessMessage"] = "Police station details updated successfully.";

            return RedirectToAction(nameof(Details), new { id });
        }
    }
}