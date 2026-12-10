using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace PoliceInvestigationMVC.ApiServices
{
    public class ApiCommunicationService
    {
        private readonly HttpClient _httpClient;
        private readonly IHttpContextAccessor _httpContextAccessor;

        // Inject HttpClient through Dependency Injection.
        public ApiCommunicationService(
            IHttpClientFactory httpClientFactory,
            IHttpContextAccessor httpContextAccessor)
        {
            _httpClient = httpClientFactory.CreateClient("PoliceInvestigationAPI");
            _httpContextAccessor = httpContextAccessor;
        }

        // Attach the current user's JWT token to protected API requests.
        private void AddJwtToken()
        {
            var token = _httpContextAccessor.HttpContext?
                .Session.GetString("JWToken");

            var hasToken = !string.IsNullOrWhiteSpace(token);

            _httpClient.DefaultRequestHeaders.Authorization =
                hasToken
                    ? new AuthenticationHeaderValue("Bearer", token)
                    : null;

            // Never log the actual JWT.
            Console.WriteLine($"JWT available in session: {hasToken}");
            Console.WriteLine(
                $"Bearer header configured: " +
                $"{_httpClient.DefaultRequestHeaders.Authorization != null}");
        }

        // Authenticate with the API and retrieve a JWT token.
        public async Task<ApiLoginResponseDto?> LoginAsync(
            string email,
            string password)
        {
            var response = await _httpClient.PostAsJsonAsync(
                "api/Auth/login",
                new
                {
                    Email = email,
                    Password = password
                });

            if (!response.IsSuccessStatusCode)
                return null;

            return await response.Content
                .ReadFromJsonAsync<ApiLoginResponseDto>();
        }


        // Retrieve investigations from the API.
        // Administrators can optionally filter by investigating officer.
        public async Task<List<InvestigationDto>> GetInvestigationsAsync(
            int? officerId = null)
        {
            AddJwtToken();

            var url = "api/Investigations";

            if (officerId.HasValue)
            {
                url += $"?officerId={officerId.Value}";
            }

            var response = await _httpClient.GetAsync(url);

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<List<InvestigationDto>>()
                   ?? new List<InvestigationDto>();
        }

        public async Task<AdminDashboardDto> GetAdminDashboardAsync()
        {
            var session = _httpContextAccessor.HttpContext?.Session;

            Console.WriteLine(
                $"DASHBOARD SESSION - Session ID: {session?.Id ?? "No session"}");

            Console.WriteLine(
                $"DASHBOARD SESSION - Session available: {session?.IsAvailable}");

            var token = _httpContextAccessor.HttpContext?
                .Session.GetString("JWToken");

            Console.WriteLine(
                $"MVC DIAGNOSTIC - JWT exists in session: {!string.IsNullOrWhiteSpace(token)}");

            if (string.IsNullOrWhiteSpace(token))
            {
                throw new InvalidOperationException(
                    "JWT token is missing from the MVC session.");
            }

            using var request = new HttpRequestMessage(
                HttpMethod.Get, "api/AdminDashboard");

            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            Console.WriteLine(
                "MVC DIAGNOSTIC - Sending dashboard request with Bearer authentication.");

            var response = await _httpClient.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();

                Console.WriteLine(
                    $"MVC DIAGNOSTIC - API response: {(int)response.StatusCode} {response.StatusCode}");

                Console.WriteLine($"MVC DIAGNOSTIC - API response details: {error}");

                throw new HttpRequestException(
                    $"API returned {(int)response.StatusCode} ({response.StatusCode}). {error}");
            }

            return await response.Content.ReadFromJsonAsync<AdminDashboardDto>()
                ?? new AdminDashboardDto();
        }

        // Retrieve investigation summaries from the API.
        public async Task<List<CaseSummaryDto>> GetCaseSummaryAsync()
        {
            AddJwtToken();

            var response = await _httpClient.GetAsync(
                "api/Investigations/CaseSummary");

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<List<CaseSummaryDto>>()
                   ?? new List<CaseSummaryDto>();
        }

        // Retrieve the total number of open investigations from the API.
        public async Task<int> GetOpenCaseCountAsync()
        {
            AddJwtToken();

            var response = await _httpClient.GetAsync(
                "api/Investigations/OpenCaseCount");

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<int>();
        }

        // Checks whether any open investigations exist through the API.
        public async Task<bool> HasOpenCasesAsync()
        {
            AddJwtToken();

            var response = await _httpClient.GetAsync(
                "api/Investigations/HasOpenCases");

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<bool>();
        }

        // Checks whether all investigations have case numbers through the API.
        public async Task<bool> CheckCaseNumbersAsync()
        {
            AddJwtToken();

            var response = await _httpClient.GetAsync(
                "api/Investigations/CheckCaseNumbers");

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<bool>();
        }

        // Retrieves investigation totals grouped by status.
        public async Task<List<CaseStatusSummaryDto>>
            GetCasesByStatusAsync()
        {
            AddJwtToken();

            var response = await _httpClient.GetAsync(
                "api/Investigations/CasesByStatus");

            response.EnsureSuccessStatusCode();

            return await response.Content
                .ReadFromJsonAsync<List<CaseStatusSummaryDto>>()
                ?? new List<CaseStatusSummaryDto>();
        }

        // Retrieves the average investigation age from the API.
        public async Task<AverageCaseAgeDto> GetAverageCaseAgeAsync()
        {
            AddJwtToken();

            var response = await _httpClient.GetAsync(
                "api/Investigations/AverageCaseAge");

            response.EnsureSuccessStatusCode();

            return await response.Content
                .ReadFromJsonAsync<AverageCaseAgeDto>()
                ?? new AverageCaseAgeDto();
        }

        // Retrieve the first investigation through the API.
        public async Task<InvestigationDto?> GetFirstInvestigationAsync()
        {
            AddJwtToken();

            var response = await _httpClient.GetAsync(
                "api/Investigations/FirstInvestigation");

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<InvestigationDto>();
        }

        public async Task<InvestigationDto?> GetFirstInvestigationForDelegateAsync()
        {
            AddJwtToken();

            var response = await _httpClient.GetAsync(
                "api/Investigations/FirstInvestigationForDelegate");

            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<InvestigationDto>();
        }

        // Retrieves high-priority investigations from the API.
        public async Task<List<InvestigationDto>> GetHighPriorityCasesAsync()
        {
            AddJwtToken();

            var response = await _httpClient.GetAsync(
                "api/Investigations/HighPriorityCases");

            response.EnsureSuccessStatusCode();

            return await response.Content
                .ReadFromJsonAsync<List<InvestigationDto>>()
                ?? new List<InvestigationDto>();
        }

        // Retrieves closed investigations from the API.
        public async Task<List<InvestigationDto>> GetClosedCasesAsync()
        {
            AddJwtToken();

            var response = await _httpClient.GetAsync(
                "api/Investigations/ClosedCases");

            response.EnsureSuccessStatusCode();

            return await response.Content
                .ReadFromJsonAsync<List<InvestigationDto>>()
                ?? new List<InvestigationDto>();
        }

        // Retrieve one investigation using its ID.
        public async Task<InvestigationDto?> GetInvestigationByIdAsync(int id)
        {
            AddJwtToken();

            var response = await _httpClient.GetAsync(
                $"api/Investigations/{id}");

            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                return null;

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<InvestigationDto>();
        }


        public async Task<List<InvestigationDto>> GetArchivedInvestigationsAsync()
        {
            AddJwtToken();

            var response = await _httpClient.GetAsync("api/Investigations/archived");

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<List<InvestigationDto>>()
                   ?? new List<InvestigationDto>();
        }

        // Create a new investigation through the API.
        public async Task<InvestigationDto?> CreateInvestigationAsync(
            CreateInvestigationDto investigation)
        {
            AddJwtToken();

            var response = await _httpClient.PostAsJsonAsync(
                "api/Investigations", investigation);

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<InvestigationDto>();
        }

        // Update an existing investigation through the API.
        public async Task<bool> UpdateInvestigationAsync(
            int id, UpdateInvestigationDto investigation)
        {
            AddJwtToken();

            var response = await _httpClient.PutAsJsonAsync(
                $"api/Investigations/{id}", investigation);

            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                return false;

            response.EnsureSuccessStatusCode();

            return true;
        }

        // Soft-delete an investigation through the API.
        public async Task<bool> SoftDeleteInvestigationAsync(int id)
        {
            AddJwtToken();

            var response = await _httpClient.DeleteAsync(
                $"api/Investigations/{id}");

            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                return false;

            response.EnsureSuccessStatusCode();

            return true;
        }

        // Restore a previously soft-deleted investigation.
        public async Task<bool> RestoreInvestigationAsync(int id)
        {
            AddJwtToken();

            var response = await _httpClient.PostAsync(
                $"api/Investigations/{id}/restore", null);

            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                return false;

            response.EnsureSuccessStatusCode();

            return true;
        }

        // Retrieve active police officers from the API.
        public async Task<List<PoliceOfficerDto>> GetPoliceOfficersAsync()
        {
            AddJwtToken();

            var request = new HttpRequestMessage(
                HttpMethod.Get,
                "api/Investigations/officers");

            var token = _httpClient.DefaultRequestHeaders.Authorization;

            if (token == null)
            {
                throw new InvalidOperationException(
                    "JWT Authorization header is missing.");
            }

            request.Headers.Authorization = token;

            var response = await _httpClient.SendAsync(request);

            response.EnsureSuccessStatusCode();

            return await response.Content
                .ReadFromJsonAsync<List<PoliceOfficerDto>>()
                ?? new List<PoliceOfficerDto>();
        }
    }
}