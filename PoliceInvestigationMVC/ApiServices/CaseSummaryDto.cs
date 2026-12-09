namespace PoliceInvestigationMVC.ApiServices
{
    // Defines the investigation summary information
    // received from the Web API.
    public class CaseSummaryDto
    {
        public string CaseNumber { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;

        public string Status { get; set; } = string.Empty;
    }
}