namespace PoliceInvestigationMVC.API.DTOs
{
    // Information returned when retrieving an investigation team assignment.
    public class InvestigationOfficerDto
    {
        public int InvestigationId { get; set; }

        public int PoliceOfficerId { get; set; }

        public string TeamRole { get; set; } = "Team Member";

        public DateTime AssignedDate { get; set; }

        public string? CaseNumber { get; set; }

        public string? InvestigationTitle { get; set; }

        public string? PoliceOfficerName { get; set; }
    }

    // Information required when creating an assignment.
    public class CreateInvestigationOfficerDto
    {
        public int InvestigationId { get; set; }

        public int PoliceOfficerId { get; set; }

        public string TeamRole { get; set; } = "Team Member";
    }

    // Information required when updating an assignment's team role.
    public class UpdateInvestigationOfficerDto
    {
        public string TeamRole { get; set; } = string.Empty;
    }
}