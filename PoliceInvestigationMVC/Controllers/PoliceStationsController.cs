using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PoliceInvestigationMVC.ApiServices;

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
    }
}