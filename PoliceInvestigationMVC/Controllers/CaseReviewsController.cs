using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using PoliceInvestigationMVC.ApiServices;
using PoliceInvestigationMVC.ViewModels;
using System.Net;
using System.Text.Json;

namespace PoliceInvestigationMVC.Controllers
{
    public class CaseReviewsController : Controller
    {
        private readonly ApiCommunicationService _apiService;

        public CaseReviewsController(ApiCommunicationService apiService)
        {
            _apiService = apiService;
        }

        // Displays all case reviews.
        public async Task<IActionResult> Index()
        {
            var reviews = await _apiService.GetCaseReviewsAsync();

            return View(reviews);
        }

        // Displays the Create Case Review form.
        public async Task<IActionResult> Create()
        {
            await LoadInvestigationsAsync();

            return View(new CaseReviewViewModel());
        }

        // Creates a new case review through the API.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CaseReviewViewModel review)
        {
            if (ModelState.IsValid)
            {
                var response =
                    await _apiService.CreateCaseReviewAsync(review);

                if (response.IsSuccessStatusCode)
                {
                    return RedirectToAction(nameof(Index));
                }

                var error = await ReadApiErrorAsync(response);

                ModelState.AddModelError(
                    nameof(review.InvestigationId),
                    error);
            }

            await LoadInvestigationsAsync(review.InvestigationId);

            return View(review);
        }

        // Displays the Edit Case Review form.
        public async Task<IActionResult> Edit(int id)
        {
            var review = await _apiService.GetCaseReviewByIdAsync(id);

            if (review == null)
            {
                return NotFound();
            }

            return View(review);
        }

        // Updates an existing case review through the API.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            CaseReviewViewModel review)
        {
            if (id != review.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(review);
            }

            var response =
                await _apiService.UpdateCaseReviewAsync(id, review);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return NotFound();
            }

            if (response.IsSuccessStatusCode)
            {
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(
                string.Empty,
                await ReadApiErrorAsync(response));

            return View(review);
        }

        // Displays a case review before deletion.
        public async Task<IActionResult> Delete(int id)
        {
            var review = await _apiService.GetCaseReviewByIdAsync(id);

            if (review == null)
            {
                return NotFound();
            }

            return View(review);
        }

        // Deletes a case review through the API.
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var response =
                await _apiService.DeleteCaseReviewAsync(id);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return NotFound();
            }

            if (response.IsSuccessStatusCode)
            {
                return RedirectToAction(nameof(Index));
            }

            TempData["ErrorMessage"] = await ReadApiErrorAsync(response);

            return RedirectToAction(nameof(Index));
        }

        // Loads investigation case numbers for the Create dropdown.
        private async Task LoadInvestigationsAsync(
            int? selectedInvestigationId = null)
        {
            var investigations =
                await _apiService.GetInvestigationsAsync();

            ViewData["InvestigationId"] = new SelectList(
                investigations,
                "Id",
                "CaseNumber",
                selectedInvestigationId);
        }

        // Reads an error message returned by the API.
        private static async Task<string> ReadApiErrorAsync(
            HttpResponseMessage response)
        {
            var content =
                await response.Content.ReadAsStringAsync();

            try
            {
                using var document = JsonDocument.Parse(content);

                if (document.RootElement.TryGetProperty(
                    "message", out var message))
                {
                    return message.GetString()
                        ?? "The request could not be completed.";
                }

                if (document.RootElement.TryGetProperty(
                    "title", out var title))
                {
                    return title.GetString()
                        ?? "The request could not be completed.";
                }
            }
            catch (JsonException)
            {
                // The API did not return a JSON error response.
            }

            return string.IsNullOrWhiteSpace(content)
                ? $"The request failed with status {(int)response.StatusCode}."
                : content;
        }
    }
}