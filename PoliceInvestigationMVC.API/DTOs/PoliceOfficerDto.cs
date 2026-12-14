namespace PoliceInvestigationMVC.API.DTOs
{
    public class PoliceOfficerDto
    {
        public int Id { get; set; }
        public string ServiceNumber { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Rank { get; set; } = string.Empty;
        public int StationId { get; set; }
        public string StationName { get; set; } = string.Empty;
        public string ContactNumber { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string EmploymentStatus { get; set; } = string.Empty;
    }
}