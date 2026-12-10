using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PoliceInvestigationMVC.ApiServices;

namespace PoliceInvestigationMVC.Controllers
{
    [Authorize(Roles = "Administrator")]
    public class AdminDashboardController : Controller
    {
        private readonly ApiCommunicationService _apiService;

        public AdminDashboardController(
            ApiCommunicationService apiService)
        {
            _apiService = apiService;
        }

        public async Task<IActionResult> Index()
        {
            var dashboard = await _apiService.GetAdminDashboardAsync();

            ViewBag.TotalCases = dashboard.TotalCases;
            ViewBag.OpenCases = dashboard.OpenCases;
            ViewBag.ClosedCases = dashboard.ClosedCases;
            ViewBag.UnassignedCases = dashboard.UnassignedCases;
            ViewBag.TotalOfficers = dashboard.TotalOfficers;
            ViewBag.TotalStations = dashboard.TotalStations;

            ViewBag.UnassignedInvestigations =
                dashboard.UnassignedInvestigations;

            return View();
        }
    }
}