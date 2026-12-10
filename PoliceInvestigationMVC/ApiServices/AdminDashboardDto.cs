using System;
using System.Collections.Generic;

namespace PoliceInvestigationMVC.ApiServices
{
    public class AdminDashboardDto
    {
        public int TotalCases { get; set; }
        public int OpenCases { get; set; }
        public int ClosedCases { get; set; }
        public int UnassignedCases { get; set; }
        public int TotalOfficers { get; set; }
        public int TotalStations { get; set; }

        public List<UnassignedInvestigationDto> UnassignedInvestigations
        {
            get; set;
        } = new();
    }

    public class UnassignedInvestigationDto
    {
        public int Id { get; set; }
        public string CaseNumber { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string CrimeCategory { get; set; } = string.Empty;
        public DateTime DateCreated { get; set; }
    }
}