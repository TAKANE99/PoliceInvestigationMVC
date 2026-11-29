using System.ComponentModel.DataAnnotations;

namespace PoliceInvestigationMVC.API.DTOs
{
    public class UpdateInvestigationDto
    {
        [Required]
        [StringLength(50)]
        public string CaseNumber { get; set; } = string.Empty;

        [Required]
        [StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Description { get; set; } = string.Empty;

        [Required]
        public string Status { get; set; } = string.Empty;

        [Required]
        public string CaseType { get; set; } = string.Empty;

        [Required]
        public string Priority { get; set; } = string.Empty;

        [Required]
        public int? InvestigatingOfficerId { get; set; }
    }
}