using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PoliceInvestigationMVC.Models;
using System.Diagnostics;

namespace PoliceInvestigationMVC.Controllers
{
    // Manages the home page, dashboard redirection and privacy page.
    // Restricts access to authenticated users.
    [Authorize]
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }

        // Directs users to the dashboard that matches their role.
        public IActionResult Index()
        {
            if (User.IsInRole("Administrator"))
            {
                return RedirectToAction("Index", "AdminDashboard");
            }

            if (User.IsInRole("PoliceOfficer"))
            {
                return RedirectToAction("Index", "OfficerDashboard");
            }

            return Forbid();
        }

        // Displays the application's privacy page.
        public IActionResult Privacy()
        {
            return View();
        }

        // Displays the error page with the request identifier.
        [ResponseCache(
            Duration = 0,
            Location = ResponseCacheLocation.None,
            NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id
                    ?? HttpContext.TraceIdentifier
            });
        }
    }
}
