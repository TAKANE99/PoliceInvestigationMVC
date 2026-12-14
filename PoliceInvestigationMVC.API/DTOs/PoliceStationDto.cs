namespace PoliceInvestigationMVC.API.DTOs.PoliceStations
{
    public class PoliceStationDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string StationCode { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public string Province { get; set; } = string.Empty;
        public string ContactNumber { get; set; } = string.Empty;
        public string StationCommander { get; set; } = string.Empty;

        public List<PoliceStationOfficerDto> PoliceOfficers { get; set; } = new();
    }

    public class PoliceStationOfficerDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Rank { get; set; } = string.Empty;
        public string EmploymentStatus { get; set; } = string.Empty;
    }
}
