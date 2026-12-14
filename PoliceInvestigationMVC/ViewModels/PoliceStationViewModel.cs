namespace PoliceInvestigationMVC.ViewModels
{
    public class PoliceStationViewModel
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string StationCode { get; set; } = string.Empty;

        public string Location { get; set; } = string.Empty;

        public string Province { get; set; } = string.Empty;

        public string ContactNumber { get; set; } = string.Empty;

        public string StationCommander { get; set; } = string.Empty;

        // A station can have multiple police officers.
        public List<PoliceStationOfficerViewModel> PoliceOfficers { get; set; } = new();
    }

    public class PoliceStationOfficerViewModel
    {
        public int Id { get; set; }

        public string ServiceNumber { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string Rank { get; set; } = string.Empty;

        public string ContactNumber { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string EmploymentStatus { get; set; } = string.Empty;
    }
}