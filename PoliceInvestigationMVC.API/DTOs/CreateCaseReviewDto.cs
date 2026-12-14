using System.ComponentModel.DataAnnotations;

namespace PoliceInvestigationMVC.API.DTOs
{
    public class CreateCaseReviewDto
    {
        [Required]
        public int InvestigationId { get; set; }

        [Required]
        [StringLength(1000)]
        public string ReviewComments { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string ReviewStatus { get; set; } = "Pending";
    }
}