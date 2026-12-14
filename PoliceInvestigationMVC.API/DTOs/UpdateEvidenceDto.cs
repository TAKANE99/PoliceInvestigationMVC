using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace PoliceInvestigationMVC.API.DTOs
{
    public class UpdateEvidenceDto
    {
        [Required]
        public int Id { get; set; }

        [Required]
        [StringLength(200)]
        public string Description { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string EvidenceType { get; set; } = string.Empty;

        [Required]
        public DateTime? DateCollected { get; set; }

        [Required]
        [StringLength(200)]
        public string StorageLocation { get; set; } = string.Empty;

        [Required]
        public string ChainOfCustody { get; set; } = string.Empty;

        // Newly uploaded attachments.
        public List<IFormFile> EvidenceFiles { get; set; } = new();
    }
}