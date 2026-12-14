using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PoliceInvestigationMVC.ApiServices;
using PoliceInvestigationMVC.Models;

namespace PoliceInvestigationMVC.Controllers
{
    [Authorize(Roles = "PoliceOfficer")]
    public class OfficerDashboardController : Controller
    {
        private readonly ApiCommunicationService _api;

        public OfficerDashboardController(ApiCommunicationService api)
        {
            _api = api;
        }

        public async Task<IActionResult> Index()
        {
            // Retrieve the logged-in officer's dashboard from the API.
            var dashboard = await _api.GetOfficerDashboardAsync();

            // Populate the dashboard information expected by the view.
            ViewBag.OfficerName = dashboard.OfficerName;
            ViewBag.ServiceNumber = dashboard.ServiceNumber;
            ViewBag.Rank = dashboard.Rank;
            ViewBag.StationName = dashboard.StationName;
            ViewBag.ContactNumber = dashboard.ContactNumber;
            ViewBag.Email = dashboard.Email;

            ViewBag.TotalCases = dashboard.TotalCases;
            ViewBag.OpenCases = dashboard.OpenCases;
            ViewBag.ClosedCases = dashboard.ClosedCases;

            // Convert the API DTOs into the existing MVC Investigation model.
            var investigations = dashboard.Investigations.Select(i =>
                new Investigation
                {
                    Id = i.Id,
                    CaseNumber = i.CaseNumber,
                    Title = i.Title,
                    Description = i.Description,
                    Complainant = i.Complainant,
                    CrimeCategory = i.CrimeCategory,
                    Status = i.Status,
                    IsReviewed = i.IsReviewed,
                    CaseType = i.CaseType,
                    Priority = i.Priority,
                    DateCreated = i.DateCreated,
                    InvestigatingOfficerId = i.InvestigatingOfficerId
                }).ToList();

            return View(investigations);
        }
    }
}