namespace PoliceInvestigationMVC.API.DTOs
{
    public class CaseReviewDto
    {
        public int Id { get; set; }
        public int InvestigationId { get; set; }
        public string CaseNumber { get; set; } = string.Empty;
        public string ReviewComments { get; set; } = string.Empty;
        public DateTime ReviewDate { get; set; }
        public string ReviewStatus { get; set; } = "Pending";
    }
}