using System.ComponentModel.DataAnnotations;

namespace PoliceInvestigationMVC.ViewModels
{
    public class CaseReviewViewModel
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Investigation")]
        public int InvestigationId { get; set; }

        public string CaseNumber { get; set; } = string.Empty;

        [Required]
        [StringLength(1000)]
        public string ReviewComments { get; set; } = string.Empty;

        public DateTime ReviewDate { get; set; }

        [Required]
        [StringLength(50)]
        public string ReviewStatus { get; set; } = "Pending";
    }
}
