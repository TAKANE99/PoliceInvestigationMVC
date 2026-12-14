using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace PoliceInvestigationMVC.API.DTOs
{
    // Information returned when viewing a suspect.
    public class InvestigationSuspectDto
    {
        public int Id { get; set; }

        public int InvestigationId { get; set; }

        public string? CaseNumber { get; set; }

        public string? FullName { get; set; }

        public string? IDNumber { get; set; }

        public string? ContactNumber { get; set; }

        public string? PhysicalDescription { get; set; }

        public string IdentificationStatus { get; set; } = "Unknown";

        public string ArrestStatus { get; set; } = "Not Arrested";

        public string? IdentificationMethod { get; set; }

        public string? Notes { get; set; }

        public DateTime DateRecorded { get; set; }

        public string? IDPhotoFileName { get; set; }

        public string? IDCopyFileName { get; set; }
    }

    // Information required to register a new suspect.
    public class CreateInvestigationSuspectDto
    {
        [Required]
        public int InvestigationId { get; set; }

        [StringLength(150)]
        public string? FullName { get; set; }

        [RegularExpression(@"^\d{13}$",
            ErrorMessage = "ID number must contain exactly 13 digits.")]
        public string? IDNumber { get; set; }

        [RegularExpression(@"^\d{10}$",
            ErrorMessage = "Contact number must contain exactly 10 digits.")]
        public string? ContactNumber { get; set; }

        [StringLength(500)]
        public string? PhysicalDescription { get; set; }

        [Required]
        public string IdentificationStatus { get; set; } = "Unknown";

        [Required]
        public string ArrestStatus { get; set; } = "Not Arrested";

        [StringLength(150)]
        public string? IdentificationMethod { get; set; }

        public string? Notes { get; set; }

        public IFormFile? IDPhoto { get; set; }

        public IFormFile? IDCopy { get; set; }
    }

    // Information used to update an existing suspect.
    public class UpdateInvestigationSuspectDto
    {
        [StringLength(150)]
        public string? FullName { get; set; }

        [RegularExpression(@"^\d{13}$",
            ErrorMessage = "ID number must contain exactly 13 digits.")]
        public string? IDNumber { get; set; }

        [RegularExpression(@"^\d{10}$",
            ErrorMessage = "Contact number must contain exactly 10 digits.")]
        public string? ContactNumber { get; set; }

        [StringLength(500)]
        public string? PhysicalDescription { get; set; }

        [Required]
        public string IdentificationStatus { get; set; } = "Unknown";

        [Required]
        public string ArrestStatus { get; set; } = "Not Arrested";

        [StringLength(150)]
        public string? IdentificationMethod { get; set; }

        public string? Notes { get; set; }

        // Optional replacement documents.
        // If omitted, the existing documents must be retained.
        public IFormFile? IDPhoto { get; set; }

        public IFormFile? IDCopy { get; set; }
    }
}
