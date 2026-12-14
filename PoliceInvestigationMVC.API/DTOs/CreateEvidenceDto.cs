using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace PoliceInvestigationMVC.API.DTOs
{
    public class CreateEvidenceDto
    {
        [Required]
        [StringLength(200)]
        public string Description { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string EvidenceType { get; set; } = string.Empty;

        [Required]
        [StringLength(200)]
        public string StorageLocation { get; set; } = string.Empty;

        [Required]
        public string ChainOfCustody { get; set; } = string.Empty;

        [Required]
        public int InvestigationId { get; set; }

        // Multiple evidence attachments.
        public List<IFormFile> EvidenceFiles { get; set; } = new();
    }
}
