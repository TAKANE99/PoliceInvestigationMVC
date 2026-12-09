namespace PoliceInvestigationMVC.ApiServices
{
    public class PoliceOfficerDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string ServiceNumber { get; set; } = string.Empty;

        public string Rank { get; set; } = string.Empty;

        public string EmploymentStatus { get; set; } = string.Empty;
    }
}