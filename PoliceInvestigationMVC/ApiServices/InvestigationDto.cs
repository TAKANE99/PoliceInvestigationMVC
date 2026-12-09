using System;

namespace PoliceInvestigationMVC.ApiServices
{
    // Represents investigation information received from the Web API.
    public class InvestigationDto
    {
        public int Id { get; set; }

        public string CaseNumber { get; set; } = string.Empty;

        public string Complainant { get; set; } = string.Empty;

        public string CrimeCategory { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string Status { get; set; } = string.Empty;

        public bool IsReviewed { get; set; }

        public string CaseType { get; set; } = string.Empty;

        public string Priority { get; set; } = string.Empty;

        public DateTime DateCreated { get; set; }

        public int? InvestigatingOfficerId { get; set; }

        public string? InvestigatingOfficerName { get; set; }

        public List<int> TeamOfficerIds { get; set; } = new();
    }
}