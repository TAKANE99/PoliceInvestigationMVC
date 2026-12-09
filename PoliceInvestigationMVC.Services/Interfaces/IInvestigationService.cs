using PoliceInvestigationMVC.Models;

namespace PoliceInvestigationMVC.Services.Interfaces
{
    public interface IInvestigationService
    {
        // Retrieve all active investigations.
        Task<IEnumerable<Investigation>> GetAllAsync();

        // Retrieve archived investigations.
        Task<IEnumerable<Investigation>> GetArchivedAsync();

        // Retrieve investigations for an administrator,
        // optionally filtered by investigating officer.
        Task<IEnumerable<Investigation>> GetForAdministratorAsync(
            int? officerId);

        // Retrieve investigations assigned to a specific police officer,
        // either as the lead officer or as a team member.
        Task<IEnumerable<Investigation>> GetForOfficerAsync(
            int officerId);

        // Retrieve one active investigation by ID.
        Task<Investigation?> GetByIdAsync(int id);

        // Create a new investigation.
        Task<Investigation> CreateAsync(Investigation investigation);

        // Create a new investigation and assign the selected team officers.
        Task<Investigation> CreateWithTeamAsync(
            Investigation investigation,
            int[] teamOfficerIds);

        // Update an investigation and its assigned team.
        // Administrators may also update the lead officer and review status.
        Task<bool> UpdateInvestigationWithTeamAsync(
            Investigation investigation,
            int[] teamOfficerIds,
            bool isAdministrator);

        // Update an existing investigation.
        Task<bool> UpdateAsync(Investigation investigation);

        // Soft-delete an investigation by marking it as archived.
        // The record remains in the database.
        Task<bool> SoftDeleteAsync(int id);

        // Restore an archived investigation and make it active again.
        Task<bool> RestoreAsync(int id);

        // Retrieve active police officers for dropdowns and assignments.
        Task<IEnumerable<PoliceOfficer>> GetAllPoliceOfficersAsync();
    }
}