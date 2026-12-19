using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoliceInvestigationMVC.API.DTOs.PoliceStations;
using PoliceInvestigationMVC.Data;
using System.Security.Claims;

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

        // Gets the station assigned to the logged-in Administrator.
        private async Task<int?> GetAdministratorStationIdAsync()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return null;

            return await _context.Users
                .Where(u => u.Id == userId)
                .Select(u => u.StationId)
                .FirstOrDefaultAsync();
        }

        // GET: api/PoliceStations
        [HttpGet]
        public async Task<ActionResult<List<PoliceStationDto>>> GetPoliceStations()
        {
            var stationId = await GetAdministratorStationIdAsync();

            if (stationId == null)
            {
                return Forbid();
            }

            var stations = await _context.PoliceStations
                .AsNoTracking()
                .Where(s => s.Id == stationId.Value)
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

        // GET: api/PoliceStations/{id}
        [HttpGet("{id:int}")]
        public async Task<ActionResult<PoliceStationDto>> GetPoliceStation(int id)
        {
            var stationId = await GetAdministratorStationIdAsync();

            if (stationId == null || stationId.Value != id)
            {
                return NotFound(new
                {
                    message = "Police station was not found."
                });
            }

            var station = await _context.PoliceStations
                .AsNoTracking()
                .Where(s => s.Id == stationId.Value)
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
                    message = "Police station was not found."
                });
            }

            return Ok(station);
        }

        // PUT: api/PoliceStations/{id}
        // Updates the station belonging to the logged-in Administrator.
        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdatePoliceStation(
            int id,
            UpdatePoliceStationDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var stationId = await GetAdministratorStationIdAsync();

            if (stationId == null || stationId.Value != id)
            {
                return NotFound(new
                {
                    message = "Police station was not found."
                });
            }

            var station = await _context.PoliceStations
                .FirstOrDefaultAsync(s => s.Id == stationId.Value);

            if (station == null)
            {
                return NotFound(new
                {
                    message = "Police station was not found."
                });
            }

            // Ensure the station code remains unique across all stations.
            var stationCodeExists = await _context.PoliceStations
                .AnyAsync(s =>
                    s.StationCode == dto.StationCode &&
                    s.Id != stationId.Value);

            if (stationCodeExists)
            {
                return BadRequest(new
                {
                    message = "This station code is already being used by another police station."
                });
            }

            station.Name = dto.Name.Trim();
            station.StationCode = dto.StationCode.Trim();
            station.Location = dto.Location.Trim();
            station.Province = dto.Province.Trim();
            station.ContactNumber = dto.ContactNumber.Trim();
            station.StationCommander = dto.StationCommander.Trim();

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Police station updated successfully."
            });
        }
    }
}