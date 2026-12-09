using System.ComponentModel.DataAnnotations;

namespace PoliceInvestigationMVC.ApiServices
{
    // Defines the information MVC sends to the API
    // when creating a new investigation.
    public class CreateInvestigationDto
    {
        [Required]
        [StringLength(50)]
        public string CaseNumber { get; set; } = string.Empty;

        [Required]
        [StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Description { get; set; } = string.Empty;

        public string Complainant { get; set; } = string.Empty;

        public string CrimeCategory { get; set; } = string.Empty;

        [Required]
        public string Status { get; set; } = "Open";

        [Required]
        public string CaseType { get; set; } = string.Empty;

        [Required]
        public string Priority { get; set; } = string.Empty;

        [Required]
        public int? InvestigatingOfficerId { get; set; }

        public int[] TeamOfficerIds { get; set; } = Array.Empty<int>();
    }
}