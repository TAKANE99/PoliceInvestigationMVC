using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoliceInvestigationMVC.Data;

public class PoliceStationsController : Controller
{
    // Stores the database context to provide access to police officer records.
    private readonly ApplicationDbContext _context;

    // Receives the database context through dependency injection.
    public PoliceStationsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Displays all registered police stations.
    public async Task<IActionResult> Index()
    {
        return View(await _context.PoliceStations.ToListAsync());
    }

    // Displays details of a selected police station.
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var policeStation = await _context.PoliceStations
            .Include(s => s.PoliceOfficers)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (policeStation == null)
        {
            return NotFound();
        }

        return View(policeStation);
    }
}