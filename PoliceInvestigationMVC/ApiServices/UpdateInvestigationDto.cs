using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace PoliceInvestigationMVC.ApiServices
{
    // Defines the information MVC sends to the API
    // when updating an existing investigation.
    public class UpdateInvestigationDto
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string CaseNumber { get; set; } = string.Empty;

        [Required]
        [StringLength(150)]
        public string Complainant { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string CrimeCategory { get; set; } = string.Empty;

        [Required]
        [StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Description { get; set; } = string.Empty;

        [Required]
        public string Status { get; set; } = string.Empty;

        public bool IsReviewed { get; set; }

        [Required]
        public string CaseType { get; set; } = string.Empty;

        [Required]
        public string Priority { get; set; } = string.Empty;

        public DateTime DateCreated { get; set; }

        public int? InvestigatingOfficerId { get; set; }

        public int[] TeamOfficerIds { get; set; } = Array.Empty<int>();
    }
}