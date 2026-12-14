using System.Collections.Generic;

namespace PoliceInvestigationMVC.API.DTOs
{
    public class OfficerDashboardDto
    {
        public string OfficerName { get; set; } = string.Empty;

        public string ServiceNumber { get; set; } = string.Empty;

        public string Rank { get; set; } = string.Empty;

        public string? StationName { get; set; }

        public string? ContactNumber { get; set; }

        public string? Email { get; set; }

        public int TotalCases { get; set; }

        public int OpenCases { get; set; }

        public int ClosedCases { get; set; }

        public List<InvestigationDto> Investigations { get; set; } = new();
    }
}
