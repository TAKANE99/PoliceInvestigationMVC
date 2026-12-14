using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoliceInvestigationMVC.API.DTOs.PoliceStations;
using PoliceInvestigationMVC.Data;
using Microsoft.AspNetCore.Authorization;

namespace PoliceInvestigationMVC.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Administrator")]
    public class PoliceStationsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public PoliceStationsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/PoliceStations
        [HttpGet]
        public async Task<ActionResult<List<PoliceStationDto>>> GetPoliceStations()
        {
            var stations = await _context.PoliceStations
                .AsNoTracking()
                .OrderBy(s => s.Name)
                .Select(s => new PoliceStationDto
                {
                    Id = s.Id,
                    Name = s.Name,
                    StationCode = s.StationCode,
                    Location = s.Location,
                    Province = s.Province,
                    ContactNumber = s.ContactNumber,
                    StationCommander = s.StationCommander
                })
                .ToListAsync();

            return Ok(stations);
        }

        // GET: api/PoliceStations/1011
        [HttpGet("{id:int}")]
        public async Task<ActionResult<PoliceStationDto>> GetPoliceStation(int id)
        {
            var station = await _context.PoliceStations
                .AsNoTracking()
                .Where(s => s.Id == id)
                .Select(s => new PoliceStationDto
                {
                    Id = s.Id,
                    Name = s.Name,
                    StationCode = s.StationCode,
                    Location = s.Location,
                    Province = s.Province,
                    ContactNumber = s.ContactNumber,
                    StationCommander = s.StationCommander,

                    PoliceOfficers = s.PoliceOfficers
                        .OrderBy(o => o.Name)
                        .Select(o => new PoliceStationOfficerDto
                        {
                            Id = o.Id,
                            Name = o.Name,
                            Rank = o.Rank,
                            EmploymentStatus = o.EmploymentStatus
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync();

            if (station == null)
            {
                return NotFound(new
                {
                    message = $"Police station with ID {id} was not found."
                });
            }

            return Ok(station);
        }
    }
}