using System;

namespace PoliceInvestigationMVC.API.DTOs
{
    // DTO: Defines the investigation information returned by the API.
    public class InvestigationDto
    {
        public int Id { get; set; }

        public string CaseNumber { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string Status { get; set; } = string.Empty;

        public string CaseType { get; set; } = string.Empty;

        public string Priority { get; set; } = string.Empty;

        public DateTime DateCreated { get; set; }

        public int? InvestigatingOfficerId { get; set; }
    }
}