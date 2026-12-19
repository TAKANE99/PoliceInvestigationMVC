using System.ComponentModel.DataAnnotations;

namespace PoliceInvestigationMVC.API.DTOs.PoliceStations
{
    public class UpdatePoliceStationDto
    {
        [Required]
        public string Name { get; set; } = string.Empty;

        [Required]
        public string StationCode { get; set; } = string.Empty;

        [Required]
        public string Location { get; set; } = string.Empty;

        [Required]
        public string Province { get; set; } = string.Empty;

        [Required]
        public string ContactNumber { get; set; } = string.Empty;

        [Required]
        public string StationCommander { get; set; } = string.Empty;
    }
}