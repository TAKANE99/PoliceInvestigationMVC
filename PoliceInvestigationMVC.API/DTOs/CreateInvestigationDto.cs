using System.ComponentModel.DataAnnotations;

namespace PoliceInvestigationMVC.API.DTOs
{
    // Defines and validates the information .
    public class CreateInvestigationDto
    {
        
        [StringLength(50)]
        public string CaseNumber { get; set; } = string.Empty;

        [Required]
        [StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Description { get; set; } = string.Empty;

        [Required]
        [StringLength(150)]
        public string Complainant { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string CrimeCategory { get; set; } = string.Empty;

        [Required]
        public string Status { get; set; } = "Open";

        [Required]
        public string CaseType { get; set; } = string.Empty;

        [Required]
        public string Priority { get; set; } = string.Empty;

        [Required]
        public int? InvestigatingOfficerId { get; set; }

        // Additional police officers assigned to the investigation team.
        public int[] TeamOfficerIds { get; set; } = Array.Empty<int>();
    }
}