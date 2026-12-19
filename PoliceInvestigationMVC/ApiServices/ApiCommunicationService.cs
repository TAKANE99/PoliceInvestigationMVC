using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;
using PoliceInvestigationMVC.ViewModels;
using System.Text.Json;
using PoliceInvestigationMVC.API.DTOs;
using System.Text;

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

            var responseContent = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                string? errorMessage = null;

                try
                {
                    using var document =
                        System.Text.Json.JsonDocument.Parse(responseContent);

                    if (document.RootElement.TryGetProperty(
                        "message", out var messageElement))
                    {
                        errorMessage = messageElement.GetString();
                    }
                }
                catch (System.Text.Json.JsonException)
                {
                    // Keep the fallback message if the response is not valid JSON.
                }

                return new ApiLoginResponseDto
                {
                    ErrorMessage = errorMessage ??
                        "Login failed. Please check your details or contact your Administrator."
                };
            }

            return System.Text.Json.JsonSerializer.Deserialize<ApiLoginResponseDto>(
                responseContent,
                new System.Text.Json.JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
        }

        // Changes the logged-in user's temporary password through the API.
        public async Task<HttpResponseMessage> ChangeTemporaryPasswordAsync(
            string currentPassword,
            string newPassword)
        {
            AddJwtToken();

            var response = await _httpClient.PostAsJsonAsync(
                "api/Auth/change-temporary-password",
                new
                {
                    CurrentPassword = currentPassword,
                    NewPassword = newPassword
                });

            return response;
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

        // Retrieve all police stations through the API.
        public async Task<List<PoliceStationViewModel>> GetPoliceStationsAsync()
        {
            AddJwtToken();

            var response = await _httpClient.GetAsync("api/PoliceStations");

            response.EnsureSuccessStatusCode();

            return await response.Content
                .ReadFromJsonAsync<List<PoliceStationViewModel>>()
                ?? new List<PoliceStationViewModel>();
        }

        // Retrieve one police station and its personnel through the API.
        public async Task<PoliceStationViewModel?> GetPoliceStationByIdAsync(int id)
        {
            AddJwtToken();

            var response = await _httpClient.GetAsync($"api/PoliceStations/{id}");

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();

            return await response.Content
                .ReadFromJsonAsync<PoliceStationViewModel>();
        }

        // Update a police station through the API.
        public async Task<bool> UpdatePoliceStationAsync(
            int id,
            PoliceStationViewModel station)
        {
            AddJwtToken();

            var response = await _httpClient.PutAsJsonAsync(
                $"api/PoliceStations/{id}",
                new
                {
                    station.Name,
                    station.StationCode,
                    station.Location,
                    station.Province,
                    station.ContactNumber,
                    station.StationCommander
                });

            return response.IsSuccessStatusCode;
        }

        // Retrieves police officers through the API.
        // Optionally filters officers by police station.
        public async Task<List<PoliceOfficerViewModel>>
            GetPoliceOfficersForManagementAsync(int? stationId = null)
        {
            AddJwtToken();

            var url = "api/PoliceOfficers";

            if (stationId.HasValue)
            {
                url += $"?stationId={stationId.Value}";
            }

            var response = await _httpClient.GetAsync(url);

            response.EnsureSuccessStatusCode();

            return await response.Content
                .ReadFromJsonAsync<List<PoliceOfficerViewModel>>()
                ?? new List<PoliceOfficerViewModel>();
        }

        // Retrieves one officer through the API.
        public async Task<PoliceOfficerViewModel?> GetPoliceOfficerByIdAsync(int id)
        {
            AddJwtToken();

            var response = await _httpClient.GetAsync($"api/PoliceOfficers/{id}");

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();

            return await response.Content
                .ReadFromJsonAsync<PoliceOfficerViewModel>();
        }

        // Creates a police officer and login account through the API.
        public async Task<(
            bool Success,
            string? ErrorMessage,
            HttpStatusCode StatusCode,
            CreatePoliceOfficerResponseDto? Officer)>
            CreatePoliceOfficerAsync(PoliceOfficerViewModel officer)
        {
            AddJwtToken();

            var response = await _httpClient.PostAsJsonAsync(
                "api/PoliceOfficers",
                new
                {
                    officer.ServiceNumber,
                    officer.Name,
                    officer.Rank,
                    officer.StationId,
                    officer.ContactNumber,
                    officer.Email,
                    officer.EmploymentStatus
                });

            if (!response.IsSuccessStatusCode)
            {
                var error = await ReadApiErrorMessageAsync(response);

                return (false, error, response.StatusCode, null);
            }

            var createdOfficer =
                await response.Content.ReadFromJsonAsync<CreatePoliceOfficerResponseDto>();

            if (createdOfficer == null)
            {
                return (
                    false,
                    "The officer was created, but the API did not return the login details.",
                    response.StatusCode,
                    null);
            }

            return (true, null, response.StatusCode, createdOfficer);
        }

        // Updates a police officer through the API.
        public async Task<(bool Success, string? ErrorMessage, HttpStatusCode StatusCode)>
            UpdatePoliceOfficerAsync(int id, PoliceOfficerViewModel officer)
        {
            AddJwtToken();

            var response = await _httpClient.PutAsJsonAsync(
                $"api/PoliceOfficers/{id}",
                new
                {
                    officer.ServiceNumber,
                    officer.Name,
                    officer.Rank,
                    officer.StationId,
                    officer.ContactNumber,
                    officer.Email,
                    officer.EmploymentStatus
                });

            if (!response.IsSuccessStatusCode)
            {
                var error = await ReadApiErrorMessageAsync(response);

                return (false, error, response.StatusCode);
            }

            return (true, null, response.StatusCode);
        }

        // Deletes a police officer through the API.
        public async Task<(bool Success, string? ErrorMessage, HttpStatusCode StatusCode)>
            DeletePoliceOfficerAsync(int id)
        {
            AddJwtToken();

            var response = await _httpClient.DeleteAsync(
                $"api/PoliceOfficers/{id}");

            if (!response.IsSuccessStatusCode)
            {
                var error = await ReadApiErrorMessageAsync(response);

                return (false, error, response.StatusCode);
            }

            return (true, null, response.StatusCode);
        }

        // Extracts an error message returned by the API.
        private static async Task<string> ReadApiErrorMessageAsync(
            HttpResponseMessage response)
        {
            var content = await response.Content.ReadAsStringAsync();

            try
            {
                using var document = JsonDocument.Parse(content);

                if (document.RootElement.TryGetProperty(
                    "message", out var message))
                {
                    return message.GetString() ?? "The API request failed.";
                }
            }
            catch (JsonException)
            {
                // The API did not return a JSON error message.
            }

            return string.IsNullOrWhiteSpace(content)
                ? $"The API request failed: {(int)response.StatusCode}."
                : content;
        }

        // Retrieves all case reviews from the API.
        public async Task<List<CaseReviewViewModel>> GetCaseReviewsAsync()
        {
            AddJwtToken();

            var response = await _httpClient.GetAsync("api/CaseReviews");

            response.EnsureSuccessStatusCode();

            return await response.Content
                .ReadFromJsonAsync<List<CaseReviewViewModel>>()
                ?? new List<CaseReviewViewModel>();
        }

        // Retrieves one case review from the API.
        public async Task<CaseReviewViewModel?> GetCaseReviewByIdAsync(int id)
        {
            AddJwtToken();

            var response = await _httpClient.GetAsync($"api/CaseReviews/{id}");

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();

            return await response.Content
                .ReadFromJsonAsync<CaseReviewViewModel>();
        }

        // Creates a case review through the API.
        public async Task<HttpResponseMessage> CreateCaseReviewAsync(
            CaseReviewViewModel review)
        {
            AddJwtToken();

            return await _httpClient.PostAsJsonAsync(
                "api/CaseReviews",
                new
                {
                    review.InvestigationId,
                    review.ReviewComments,
                    review.ReviewStatus
                });
        }

        // Updates a case review through the API.
        public async Task<HttpResponseMessage> UpdateCaseReviewAsync(
            int id,
            CaseReviewViewModel review)
        {
            AddJwtToken();

            return await _httpClient.PutAsJsonAsync(
                $"api/CaseReviews/{id}",
                new
                {
                    review.ReviewComments,
                    review.ReviewStatus
                });
        }

        // Deletes a case review through the API.
        public async Task<HttpResponseMessage> DeleteCaseReviewAsync(int id)
        {
            AddJwtToken();

            return await _httpClient.DeleteAsync($"api/CaseReviews/{id}");
        }

        // Retrieve evidence records through the API.
        public async Task<List<EvidenceDto>> GetEvidencesAsync()
        {
            AddJwtToken();

            var response = await _httpClient.GetAsync("api/Evidences");
            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<List<EvidenceDto>>()
                   ?? new List<EvidenceDto>();
        }

        // Retrieve evidence records linked to one investigation.
        public async Task<List<EvidenceDto>> GetEvidenceByInvestigationAsync(
            int investigationId)
        {
            AddJwtToken();

            var response = await _httpClient.GetAsync(
                $"api/Evidences/by-investigation/{investigationId}");

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<List<EvidenceDto>>()
                   ?? new List<EvidenceDto>();
        }

        // Retrieve one evidence record.
        public async Task<EvidenceDto?> GetEvidenceByIdAsync(int id)
        {
            AddJwtToken();

            var response = await _httpClient.GetAsync($"api/Evidences/{id}");

            if (response.StatusCode == HttpStatusCode.NotFound)
                return null;

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<EvidenceDto>();
        }

        // Create an evidence record with multiple uploaded attachments.
        public async Task<EvidenceDto?> CreateEvidenceAsync(CreateEvidenceDto dto)
        {
            AddJwtToken();

            using var content = new MultipartFormDataContent();

            content.Add(new StringContent(dto.Description), "Description");
            content.Add(new StringContent(dto.EvidenceType), "EvidenceType");
            content.Add(new StringContent(dto.StorageLocation), "StorageLocation");
            content.Add(new StringContent(dto.ChainOfCustody), "ChainOfCustody");
            content.Add(
                new StringContent(dto.InvestigationId.ToString()),
                "InvestigationId");

            foreach (var file in dto.EvidenceFiles.Where(f => f.Length > 0))
            {
                var streamContent = new StreamContent(file.OpenReadStream());
                streamContent.Headers.ContentType =
                    new MediaTypeHeaderValue(
                        string.IsNullOrWhiteSpace(file.ContentType)
                            ? "application/octet-stream"
                            : file.ContentType);

                content.Add(streamContent, "EvidenceFiles", file.FileName);
            }

            var response = await _httpClient.PostAsync(
                "api/Evidences", content);

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<EvidenceDto>();
        }

        // Update an evidence record and add any new attachments.
        public async Task<bool> UpdateEvidenceAsync(
            int id,
            UpdateEvidenceDto dto)
        {
            AddJwtToken();

            using var content = new MultipartFormDataContent();

            content.Add(new StringContent(dto.Id.ToString()), "Id");
            content.Add(new StringContent(dto.Description), "Description");
            content.Add(new StringContent(dto.EvidenceType), "EvidenceType");

            if (dto.DateCollected.HasValue)
            {
                content.Add(
                    new StringContent(dto.DateCollected.Value.ToString("O")),
                    "DateCollected");
            }

            content.Add(new StringContent(dto.StorageLocation), "StorageLocation");
            content.Add(new StringContent(dto.ChainOfCustody), "ChainOfCustody");

            foreach (var file in dto.EvidenceFiles.Where(f => f.Length > 0))
            {
                var streamContent = new StreamContent(file.OpenReadStream());
                streamContent.Headers.ContentType =
                    new MediaTypeHeaderValue(
                        string.IsNullOrWhiteSpace(file.ContentType)
                            ? "application/octet-stream"
                            : file.ContentType);

                content.Add(streamContent, "EvidenceFiles", file.FileName);
            }

            var response = await _httpClient.PutAsync(
                $"api/Evidences/{id}", content);

            if (response.StatusCode == HttpStatusCode.NotFound)
                return false;

            response.EnsureSuccessStatusCode();

            return true;
        }

        // Download the original evidence file.
        public async Task<(byte[] Content, string FileName, string ContentType)?>
            DownloadEvidenceAsync(int id)
        {
            AddJwtToken();

            var response = await _httpClient.GetAsync(
                $"api/Evidences/{id}/download");

            if (response.StatusCode == HttpStatusCode.NotFound)
                return null;

            response.EnsureSuccessStatusCode();

            var fileName = response.Content.Headers.ContentDisposition?
                .FileNameStar
                ?? response.Content.Headers.ContentDisposition?.FileName
                ?? "EvidenceFile";

            return (
                await response.Content.ReadAsByteArrayAsync(),
                fileName.Trim('"'),
                response.Content.Headers.ContentType?.MediaType
                    ?? "application/octet-stream");
        }

        // Download an individual evidence attachment.
        public async Task<(byte[] Content, string FileName, string ContentType)?>
            DownloadEvidenceAttachmentAsync(int fileId)
        {
            AddJwtToken();

            var response = await _httpClient.GetAsync(
                $"api/Evidences/attachments/{fileId}/download");

            if (response.StatusCode == HttpStatusCode.NotFound)
                return null;

            response.EnsureSuccessStatusCode();

            var fileName = response.Content.Headers.ContentDisposition?
                .FileNameStar
                ?? response.Content.Headers.ContentDisposition?.FileName
                ?? "EvidenceAttachment";

            return (
                await response.Content.ReadAsByteArrayAsync(),
                fileName.Trim('"'),
                response.Content.Headers.ContentType?.MediaType
                    ?? "application/octet-stream");
        }

        // Retrieve the logged-in Police Officer's dashboard through the API.
        public async Task<OfficerDashboardDto> GetOfficerDashboardAsync()
        {
            AddJwtToken();

            var response = await _httpClient.GetAsync(
                "api/OfficerDashboard");

            response.EnsureSuccessStatusCode();

            return await response.Content
                .ReadFromJsonAsync<OfficerDashboardDto>()
                ?? new OfficerDashboardDto();
        }

        // Retrieve all investigation team assignments from the API.
        public async Task<List<InvestigationOfficerDto>>
            GetInvestigationOfficerAssignmentsAsync()
        {
            AddJwtToken();

            var response = await _httpClient.GetAsync(
                "api/InvestigationOfficers");

            response.EnsureSuccessStatusCode();

            return await response.Content
                .ReadFromJsonAsync<List<InvestigationOfficerDto>>()
                ?? new List<InvestigationOfficerDto>();
        }

        // Retrieve one investigation team assignment.
        public async Task<InvestigationOfficerDto?>
            GetInvestigationOfficerAssignmentAsync(
                int investigationId,
                int policeOfficerId)
        {
            AddJwtToken();

            var response = await _httpClient.GetAsync(
                $"api/InvestigationOfficers/{investigationId}/{policeOfficerId}");

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();

            return await response.Content
                .ReadFromJsonAsync<InvestigationOfficerDto>();
        }

        // Create a new investigation team assignment.
        public async Task CreateInvestigationOfficerAssignmentAsync(
            CreateInvestigationOfficerDto dto)
        {
            AddJwtToken();

            var response = await _httpClient.PostAsJsonAsync(
                "api/InvestigationOfficers",
                dto);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();

                throw new HttpRequestException(
                    string.IsNullOrWhiteSpace(error)
                        ? $"API request failed: {response.StatusCode}"
                        : error,
                    null,
                    response.StatusCode);
            }
        }

        // Update an existing assignment's team role.
        public async Task UpdateInvestigationOfficerAssignmentAsync(
            int investigationId,
            int policeOfficerId,
            UpdateInvestigationOfficerDto dto)
        {
            AddJwtToken();

            var response = await _httpClient.PutAsJsonAsync(
                $"api/InvestigationOfficers/{investigationId}/{policeOfficerId}",
                dto);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();

                throw new HttpRequestException(
                    string.IsNullOrWhiteSpace(error)
                        ? $"API request failed: {response.StatusCode}"
                        : error,
                    null,
                    response.StatusCode);
            }
        }

        // Delete an investigation team assignment.
        public async Task DeleteInvestigationOfficerAssignmentAsync(
            int investigationId,
            int policeOfficerId)
        {
            AddJwtToken();

            var response = await _httpClient.DeleteAsync(
                $"api/InvestigationOfficers/{investigationId}/{policeOfficerId}");

            response.EnsureSuccessStatusCode();
        }

        // Retrieve investigation details for the progress recording form.
        public async Task<InvestigationProgressContextDto?>
            GetInvestigationProgressContextAsync(int investigationId)
        {
            AddJwtToken();

            var response = await _httpClient.GetAsync(
                $"api/InvestigationProgress/investigation/{investigationId}");

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();

            return await response.Content
                .ReadFromJsonAsync<InvestigationProgressContextDto>();
        }

        // Record new investigation progress through the API.
        public async Task CreateInvestigationProgressAsync(
            CreateInvestigationProgressDto dto)
        {
            AddJwtToken();

            var response = await _httpClient.PostAsJsonAsync(
                "api/InvestigationProgress",
                dto);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();

                throw new HttpRequestException(
                    string.IsNullOrWhiteSpace(error)
                        ? $"API request failed: {response.StatusCode}"
                        : error,
                    null,
                    response.StatusCode);
            }
        }

        // Retrieve progress history for an investigation.
        public async Task<List<InvestigationProgressDto>>
            GetInvestigationProgressHistoryAsync(int investigationId)
        {
            AddJwtToken();

            var response = await _httpClient.GetAsync(
                $"api/InvestigationProgress/history/{investigationId}");

            response.EnsureSuccessStatusCode();

            return await response.Content
                .ReadFromJsonAsync<List<InvestigationProgressDto>>()
                ?? new List<InvestigationProgressDto>();
        }

        // Retrieve all accessible suspect records.
        public async Task<List<InvestigationSuspectDto>>
            GetInvestigationSuspectsAsync(string? searchString = null)
        {
            AddJwtToken();

            var url = "api/InvestigationSuspects";

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                url += "?searchString=" +
                    Uri.EscapeDataString(searchString);
            }

            var response = await _httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode();

            return await response.Content
                .ReadFromJsonAsync<List<InvestigationSuspectDto>>()
                ?? new List<InvestigationSuspectDto>();
        }

        // Retrieve suspects for one investigation.
        public async Task<List<InvestigationSuspectDto>>
            GetSuspectsByInvestigationAsync(int investigationId)
        {
            AddJwtToken();

            var response = await _httpClient.GetAsync(
                $"api/InvestigationSuspects/by-investigation/{investigationId}");

            response.EnsureSuccessStatusCode();

            return await response.Content
                .ReadFromJsonAsync<List<InvestigationSuspectDto>>()
                ?? new List<InvestigationSuspectDto>();
        }

        // Retrieve one suspect.
        public async Task<InvestigationSuspectDto?>
            GetInvestigationSuspectByIdAsync(int id)
        {
            AddJwtToken();

            var response = await _httpClient.GetAsync(
                $"api/InvestigationSuspects/{id}");

            if (response.StatusCode == HttpStatusCode.NotFound)
                return null;

            response.EnsureSuccessStatusCode();

            return await response.Content
                .ReadFromJsonAsync<InvestigationSuspectDto>();
        }

        // Retrieve investigations for the registration dropdown.
        public async Task<List<InvestigationDto>>
            GetSuspectInvestigationDropdownAsync()
        {
            AddJwtToken();

            var response = await _httpClient.GetAsync(
                "api/InvestigationSuspects/investigations/dropdown");

            response.EnsureSuccessStatusCode();

            return await response.Content
                .ReadFromJsonAsync<List<InvestigationDto>>()
                ?? new List<InvestigationDto>();
        }

        // Create a suspect with optional photograph and ID copy.
        public async Task<InvestigationSuspectDto?>
            CreateInvestigationSuspectAsync(
                CreateInvestigationSuspectDto suspect)
        {
            AddJwtToken();

            using var content = new MultipartFormDataContent();

            content.Add(
                new StringContent(suspect.InvestigationId.ToString()),
                "InvestigationId");

            AddSuspectString(content, "FullName", suspect.FullName);
            AddSuspectString(content, "IDNumber", suspect.IDNumber);
            AddSuspectString(content, "ContactNumber", suspect.ContactNumber);
            AddSuspectString(content, "PhysicalDescription", suspect.PhysicalDescription);
            AddSuspectString(content, "IdentificationStatus", suspect.IdentificationStatus);
            AddSuspectString(content, "ArrestStatus", suspect.ArrestStatus);
            AddSuspectString(content, "IdentificationMethod", suspect.IdentificationMethod);
            AddSuspectString(content, "Notes", suspect.Notes);

            AddSuspectFile(content, suspect.IDPhoto, "IDPhoto");
            AddSuspectFile(content, suspect.IDCopy, "IDCopy");

            var response = await _httpClient.PostAsync(
                "api/InvestigationSuspects", content);

            response.EnsureSuccessStatusCode();

            return await response.Content
                .ReadFromJsonAsync<InvestigationSuspectDto>();
        }

        // Update suspect information and optionally replace documents.
        public async Task<InvestigationSuspectDto?>
            UpdateInvestigationSuspectAsync(
                int id,
                UpdateInvestigationSuspectDto suspect)
        {
            AddJwtToken();

            using var content = new MultipartFormDataContent();

            AddSuspectString(content, "FullName", suspect.FullName);
            AddSuspectString(content, "IDNumber", suspect.IDNumber);
            AddSuspectString(content, "ContactNumber", suspect.ContactNumber);
            AddSuspectString(content, "PhysicalDescription", suspect.PhysicalDescription);
            AddSuspectString(content, "IdentificationStatus", suspect.IdentificationStatus);
            AddSuspectString(content, "ArrestStatus", suspect.ArrestStatus);
            AddSuspectString(content, "IdentificationMethod", suspect.IdentificationMethod);
            AddSuspectString(content, "Notes", suspect.Notes);

            AddSuspectFile(content, suspect.IDPhoto, "IDPhoto");
            AddSuspectFile(content, suspect.IDCopy, "IDCopy");

            var response = await _httpClient.PutAsync(
                $"api/InvestigationSuspects/{id}", content);

            if (response.StatusCode == HttpStatusCode.NotFound)
                return null;

            response.EnsureSuccessStatusCode();

            return await response.Content
                .ReadFromJsonAsync<InvestigationSuspectDto>();
        }

        // Download suspect photograph.
        public async Task<byte[]?> DownloadSuspectPhotoAsync(int id)
        {
            AddJwtToken();

            var response = await _httpClient.GetAsync(
                $"api/InvestigationSuspects/{id}/photo");

            if (response.StatusCode == HttpStatusCode.NotFound)
                return null;

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadAsByteArrayAsync();
        }

        // Download suspect ID copy.
        public async Task<byte[]?> DownloadSuspectIDCopyAsync(int id)
        {
            AddJwtToken();

            var response = await _httpClient.GetAsync(
                $"api/InvestigationSuspects/{id}/id-copy");

            if (response.StatusCode == HttpStatusCode.NotFound)
                return null;

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadAsByteArrayAsync();
        }

        // Add text fields to multipart form data.
        private static void AddSuspectString(
            MultipartFormDataContent content,
            string name,
            string? value)
        {
            if (value != null)
            {
                content.Add(new StringContent(value), name);
            }
        }

        // Add uploaded files to multipart form data.
        private static void AddSuspectFile(
            MultipartFormDataContent content,
            IFormFile? file,
            string fieldName)
        {
            if (file == null || file.Length == 0)
                return;

            var fileContent = new StreamContent(file.OpenReadStream());

            content.Add(
                fileContent,
                fieldName,
                Path.GetFileName(file.FileName));
        }

        // Retrieve all witnesses accessible to the logged-in user.
        public async Task<List<WitnessDto>> GetWitnessesAsync(
            string? searchString = null)
        {
            AddJwtToken();

            var url = "api/Witnesses";

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                url += "?searchString=" + Uri.EscapeDataString(searchString);
            }

            var response = await _httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<List<WitnessDto>>()
                   ?? new List<WitnessDto>();
        }

        // Retrieve one witness record.
        public async Task<WitnessDto?> GetWitnessByIdAsync(int id)
        {
            AddJwtToken();

            var response = await _httpClient.GetAsync($"api/Witnesses/{id}");

            if (response.StatusCode == HttpStatusCode.NotFound)
                return null;

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<WitnessDto>();
        }

        // Retrieve witnesses linked to a particular investigation.
        public async Task<List<WitnessDto>> GetWitnessesByInvestigationAsync(
            int investigationId)
        {
            AddJwtToken();

            var response = await _httpClient.GetAsync(
                $"api/Witnesses/by-investigation/{investigationId}");

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<List<WitnessDto>>()
                   ?? new List<WitnessDto>();
        }

        // Retrieve investigations for the witness registration dropdown.
        public async Task<List<InvestigationDto>> GetWitnessInvestigationDropdownAsync()
        {
            AddJwtToken();

            var response = await _httpClient.GetAsync(
                "api/Witnesses/investigations/dropdown");

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<List<InvestigationDto>>()
                   ?? new List<InvestigationDto>();
        }

        // Register a new witness through the API.
        public async Task<WitnessDto?> CreateWitnessAsync(CreateWitnessDto dto)
        {
            AddJwtToken();

            var response = await _httpClient.PostAsJsonAsync(
                "api/Witnesses", dto);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();

                throw new HttpRequestException(
                    string.IsNullOrWhiteSpace(error)
                        ? $"API request failed: {response.StatusCode}"
                        : error,
                    null,
                    response.StatusCode);
            }

            return await response.Content.ReadFromJsonAsync<WitnessDto>();
        }

        // Update an existing witness through the API.
        public async Task<bool> UpdateWitnessAsync(
            int id,
            UpdateWitnessDto dto)
        {
            AddJwtToken();

            var response = await _httpClient.PutAsJsonAsync(
                $"api/Witnesses/{id}", dto);

            if (response.StatusCode == HttpStatusCode.NotFound)
                return false;

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();

                throw new HttpRequestException(
                    string.IsNullOrWhiteSpace(error)
                        ? $"API request failed: {response.StatusCode}"
                        : error,
                    null,
                    response.StatusCode);
            }

            return true;
        }
    }
}