namespace PoliceInvestigationMVC.API.DTOs
{
    public class EvidenceDto
    {
        public int Id { get; set; }
        public string EvidenceReference { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string EvidenceType { get; set; } = string.Empty;
        public DateTime? DateCollected { get; set; }
        public int? CollectedById { get; set; }
        public string? CollectedByName { get; set; }
        public string StorageLocation { get; set; } = string.Empty;
        public string ChainOfCustody { get; set; } = string.Empty;
        public int InvestigationId { get; set; }
        public string? CaseNumber { get; set; }
        public string? FileName { get; set; }

        public List<EvidenceFileDto> EvidenceFiles { get; set; } = new();
    }

    public class EvidenceFileDto
    {
        public int Id { get; set; }
        public int EvidenceId { get; set; }
        public string FileName { get; set; } = string.Empty;
        public DateTime DateUploaded { get; set; }
    }
}