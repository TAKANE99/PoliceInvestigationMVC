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

            // Administrator information
            ViewBag.AdministratorName = User.Identity?.Name ?? "Administrator";

            // Retrieve the Administrator's own police station through the API
            var stations = await _apiService.GetPoliceStationsAsync();

            var station = stations.FirstOrDefault();

            ViewBag.StationName = station?.Name ?? "Not available";
            ViewBag.StationContactNumber = station?.ContactNumber ?? "Not available";

            return View();
        }
    }
}