using System.ComponentModel.DataAnnotations;

namespace PoliceInvestigationMVC.API.DTOs
{
    // Information returned when viewing investigation progress.
    public class InvestigationProgressDto
    {
        public int Id { get; set; }

        public int InvestigationId { get; set; }

        public int PoliceOfficerId { get; set; }

        public string ActivityType { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public DateTime ActivityDate { get; set; }

        public DateTime DateRecorded { get; set; }

        public string? PoliceOfficerName { get; set; }

        public string? CaseNumber { get; set; }

        public string? InvestigationTitle { get; set; }
    }

    // Information required to record new investigation progress.
    public class CreateInvestigationProgressDto
    {
        [Required]
        public int InvestigationId { get; set; }

        [Required]
        [StringLength(100)]
        public string ActivityType { get; set; } = string.Empty;

        [Required]
        [StringLength(2000)]
        public string Description { get; set; } = string.Empty;
    }

    // Investigation details displayed above the progress form.
    public class InvestigationProgressContextDto
    {
        public int InvestigationId { get; set; }

        public string CaseNumber { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;
    }
}