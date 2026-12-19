namespace PoliceInvestigationMVC.ApiServices
{
    public class ApiLoginResponseDto
    {
        public string Message { get; set; } = string.Empty;

        public string ErrorMessage { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public List<string> Roles { get; set; } = new();

        public string Token { get; set; } = string.Empty;

        // Indicates whether the user must change their temporary password.
        public bool MustChangePassword { get; set; }
    }
}
