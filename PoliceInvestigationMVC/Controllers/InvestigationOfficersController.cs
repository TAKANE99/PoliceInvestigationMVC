using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using PoliceInvestigationMVC.ApiServices;
using PoliceInvestigationMVC.API.DTOs;
using PoliceInvestigationMVC.Models;

namespace PoliceInvestigationMVC.Controllers
{
    // Manages police officer assignments to investigation teams.
    public class InvestigationOfficersController : Controller
    {
        private readonly ApiCommunicationService _api;

        public InvestigationOfficersController(
            ApiCommunicationService api)
        {
            _api = api;
        }

        // Displays all investigation team assignments.
        public async Task<IActionResult> Index()
        {
            var assignments =
                await _api.GetInvestigationOfficerAssignmentsAsync();

            var model = assignments.Select(a =>
                MapToInvestigationOfficer(a)).ToList();

            return View(model);
        }

        // Displays the form for assigning an officer.
        public async Task<IActionResult> Create()
        {
            await LoadDropdowns();

            return View();
        }

        // Creates a new investigation team assignment.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            InvestigationOfficer assignment)
        {
            if (!ModelState.IsValid)
            {
                await LoadDropdowns();
                return View(assignment);
            }

            var dto = new CreateInvestigationOfficerDto
            {
                InvestigationId = assignment.InvestigationId,
                PoliceOfficerId = assignment.PoliceOfficerId,
                TeamRole = assignment.TeamRole
            };

            try
            {
                await _api.CreateInvestigationOfficerAssignmentAsync(dto);

                TempData["SuccessMessage"] =
                    "Police officer successfully assigned to the investigation.";

                return RedirectToAction(nameof(Index));
            }
            catch (HttpRequestException ex)
            {
                ModelState.AddModelError(
                    string.Empty,
                    ex.Message.Contains("already assigned",
                        StringComparison.OrdinalIgnoreCase)
                        ? "This officer is already assigned to this investigation."
                        : ex.Message);

                await LoadDropdowns();
                return View(assignment);
            }
        }

        // Displays an existing assignment for editing.
        public async Task<IActionResult> Edit(
            int investigationId,
            int policeOfficerId)
        {
            var assignment =
                await _api.GetInvestigationOfficerAssignmentAsync(
                    investigationId,
                    policeOfficerId);

            if (assignment == null)
            {
                return NotFound();
            }

            return View(MapToInvestigationOfficer(assignment));
        }

        // Updates the team role of an assigned officer.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int investigationId,
            int policeOfficerId,
            string teamRole)
        {
            var allowedRoles = new[]
            {
                "Team Leader",
                "Lead Investigator",
                "Team Member",
                "Evidence Officer"
            };

            if (!allowedRoles.Contains(teamRole))
            {
                ModelState.AddModelError(
                    "teamRole",
                    "Please select a valid team role.");

                var existing =
                    await _api.GetInvestigationOfficerAssignmentAsync(
                        investigationId,
                        policeOfficerId);

                if (existing == null)
                {
                    return NotFound();
                }

                return View(MapToInvestigationOfficer(existing));
            }

            try
            {
                var dto = new UpdateInvestigationOfficerDto
                {
                    TeamRole = teamRole
                };

                await _api.UpdateInvestigationOfficerAssignmentAsync(
                    investigationId,
                    policeOfficerId,
                    dto);

                TempData["SuccessMessage"] =
                    "Investigation team role successfully updated.";

                return RedirectToAction(nameof(Index));
            }
            catch (HttpRequestException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);

                var existing =
                    await _api.GetInvestigationOfficerAssignmentAsync(
                        investigationId,
                        policeOfficerId);

                if (existing == null)
                {
                    return NotFound();
                }

                return View(MapToInvestigationOfficer(existing));
            }
        }

        // Displays an assignment before removal.
        public async Task<IActionResult> Delete(
            int investigationId,
            int policeOfficerId)
        {
            var assignment =
                await _api.GetInvestigationOfficerAssignmentAsync(
                    investigationId,
                    policeOfficerId);

            if (assignment == null)
            {
                return NotFound();
            }

            return View(MapToInvestigationOfficer(assignment));
        }

        // Removes an officer from the investigation team.
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(
            int investigationId,
            int policeOfficerId)
        {
            try
            {
                await _api.DeleteInvestigationOfficerAssignmentAsync(
                    investigationId,
                    policeOfficerId);

                TempData["SuccessMessage"] =
                    "Police officer successfully removed from the investigation team.";
            }
            catch (HttpRequestException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        // Loads investigation and police officer dropdowns through the API.
        private async Task LoadDropdowns()
        {
            var investigations = await _api.GetInvestigationsAsync();
            var officers = await _api.GetPoliceOfficersAsync();

            ViewData["InvestigationId"] = new SelectList(
                investigations,
                "Id",
                "CaseNumber");

            ViewData["PoliceOfficerId"] = new SelectList(
                officers,
                "Id",
                "Name");
        }

        // Converts an API DTO into the existing MVC model
        // so that the current Razor views remain unchanged.
        private static InvestigationOfficer MapToInvestigationOfficer(
            InvestigationOfficerDto dto)
        {
            return new InvestigationOfficer
            {
                InvestigationId = dto.InvestigationId,
                PoliceOfficerId = dto.PoliceOfficerId,
                TeamRole = dto.TeamRole,
                AssignedDate = dto.AssignedDate,

                Investigation = new Investigation
                {
                    Id = dto.InvestigationId,
                    CaseNumber = dto.CaseNumber ?? string.Empty,
                    Title = dto.InvestigationTitle ?? string.Empty
                },

                PoliceOfficer = new PoliceOfficer
                {
                    Id = dto.PoliceOfficerId,
                    Name = dto.PoliceOfficerName ?? string.Empty
                }
            };
        }
    }
}