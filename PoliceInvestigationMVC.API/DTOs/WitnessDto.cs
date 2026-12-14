using System;
using System.ComponentModel.DataAnnotations;

namespace PoliceInvestigationMVC.API.DTOs
{
    // Data returned by the API when retrieving witness records.
    public class WitnessDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string ContactInformation { get; set; } = string.Empty;

        public string Statement { get; set; } = string.Empty;

        public DateTime StatementDate { get; set; }

        public int InvestigationId { get; set; }

        public string? CaseNumber { get; set; }
    }

    // Data received by the API when registering a new witness.
    public class CreateWitnessDto
    {
        [Required(ErrorMessage = "Witness name is required.")]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Contact number is required.")]
        [StringLength(10, MinimumLength = 10,
            ErrorMessage = "Contact number must be exactly 10 digits.")]
        [RegularExpression(@"^\d{10}$",
            ErrorMessage = "Contact number must contain exactly 10 digits.")]
        public string ContactInformation { get; set; } = string.Empty;

        [Required(ErrorMessage = "Witness statement is required.")]
        public string Statement { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select an investigation.")]
        public int InvestigationId { get; set; }
    }

    // Data received by the API when updating an existing witness.
    public class UpdateWitnessDto
    {
        [Required(ErrorMessage = "Witness name is required.")]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Contact number is required.")]
        [StringLength(10, MinimumLength = 10,
            ErrorMessage = "Contact number must be exactly 10 digits.")]
        [RegularExpression(@"^\d{10}$",
            ErrorMessage = "Contact number must contain exactly 10 digits.")]
        public string ContactInformation { get; set; } = string.Empty;

        [Required(ErrorMessage = "Witness statement is required.")]
        public string Statement { get; set; } = string.Empty;

        [Required(ErrorMessage = "Statement date is required.")]
        [DataType(DataType.Date)]
        public DateTime StatementDate { get; set; }
    }
}
