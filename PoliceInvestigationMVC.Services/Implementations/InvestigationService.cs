using Microsoft.EntityFrameworkCore;
using PoliceInvestigationMVC.Data;
using PoliceInvestigationMVC.Models;
using PoliceInvestigationMVC.Services.Interfaces;

namespace PoliceInvestigationMVC.Services.Implementations
{
    public class InvestigationService : IInvestigationService
    {
        private readonly ApplicationDbContext _context;

        // Inject the database context so this service can access
        // and save investigation data in SQL Server.
        public InvestigationService(ApplicationDbContext context)
        {
            _context = context;
        }

        // Retrieve all active investigations.
        public async Task<IEnumerable<Investigation>> GetAllAsync()
        {
            return await _context.Investigations
                .AsNoTracking()
                .ToListAsync();
        }

        // Retrieve archived investigations.
        public async Task<IEnumerable<Investigation>> GetArchivedAsync()
        {
            return await _context.Investigations
                .IgnoreQueryFilters()
                .Where(i => i.IsDeleted)
                .Include(i => i.InvestigatingOfficer)
                .AsNoTracking()
                .OrderByDescending(i => i.DateCreated)
                .ToListAsync();
        }

        // Retrieve one active investigation and its related information.
        // Include loads the related officer, team members and suspects.
        public async Task<Investigation?> GetByIdAsync(int id)
        {
            return await _context.Investigations
                .AsNoTracking()
                .Include(i => i.InvestigatingOfficer)
                .Include(i => i.InvestigationOfficers)
                    .ThenInclude(io => io.PoliceOfficer)
                .Include(i => i.InvestigationSuspects)
                .FirstOrDefaultAsync(i => i.Id == id);
        }

        // Create a new investigation and save it to the database.
        public async Task<Investigation> CreateAsync(Investigation investigation)
        {
            _context.Investigations.Add(investigation);

            await _context.SaveChangesAsync();

            return investigation;
        }

        // Create an investigation and assign its team.
        // A transaction ensures that the case and team assignments
        // are committed together, preventing partial creation.
        public async Task<Investigation> CreateWithTeamAsync(
            Investigation investigation,
            int[] teamOfficerIds)
        {
            // Start a transaction so the case and team assignments
            // are saved together.
            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            // Generate a temporary unique case number.
            investigation.CaseNumber = $"TEMP-{Guid.NewGuid():N}";

            investigation.DateCreated = DateTime.Now;
            investigation.Status = "Open";
            investigation.IsReviewed = false;

            // Save the investigation first to generate its ID.
            _context.Investigations.Add(investigation);
            await _context.SaveChangesAsync();

            // Generate the final case number using the new ID.
            investigation.CaseNumber =
                $"CAS-{DateTime.Now.Year}-{investigation.Id:D3}";

            await _context.SaveChangesAsync();

            // Remove duplicates and exclude the main investigating officer.
            var additionalOfficerIds = (teamOfficerIds ?? Array.Empty<int>())
                .Distinct()
                .Where(id => id != investigation.InvestigatingOfficerId)
                .ToArray();

            // Add the additional officers to the investigation team.
            foreach (int officerId in additionalOfficerIds)
            {
                _context.InvestigationOfficers.Add(
                    new InvestigationOfficer
                    {
                        InvestigationId = investigation.Id,
                        PoliceOfficerId = officerId,
                        TeamRole = "Team Member",
                        AssignedDate = DateTime.Now
                    });
            }

            await _context.SaveChangesAsync();

            // Confirm that all changes are committed.
            await transaction.CommitAsync();

            return investigation;
        }

        // Update the details of an existing investigation.
        public async Task<bool> UpdateAsync(Investigation investigation)
        {
            var existingInvestigation = await _context.Investigations
                .FirstOrDefaultAsync(i => i.Id == investigation.Id);

            if (existingInvestigation == null)
            {
                return false;
            }

            existingInvestigation.CaseNumber = investigation.CaseNumber;
            existingInvestigation.Complainant = investigation.Complainant;
            existingInvestigation.CrimeCategory = investigation.CrimeCategory;
            existingInvestigation.Title = investigation.Title;
            existingInvestigation.Description = investigation.Description;
            existingInvestigation.Status = investigation.Status;
            existingInvestigation.CaseType = investigation.CaseType;
            existingInvestigation.Priority = investigation.Priority;
            existingInvestigation.InvestigatingOfficerId =
                investigation.InvestigatingOfficerId;

            await _context.SaveChangesAsync();

            return true;
        }

        // Update investigation details and, when permitted,
        // manage the assigned officers and review status.
        public async Task<bool> UpdateInvestigationWithTeamAsync(
            Investigation investigation,
            int[] teamOfficerIds,
            bool isAdministrator)
        {
            var existingInvestigation = await _context.Investigations
                .FirstOrDefaultAsync(i => i.Id == investigation.Id);

            if (existingInvestigation == null)
            {
                return false;
            }

            // Update investigation information.
            existingInvestigation.CaseNumber = investigation.CaseNumber;
            existingInvestigation.Complainant = investigation.Complainant;
            existingInvestigation.CrimeCategory = investigation.CrimeCategory;
            existingInvestigation.Title = investigation.Title;
            existingInvestigation.Description = investigation.Description;
            existingInvestigation.Status = investigation.Status;
            existingInvestigation.CaseType = investigation.CaseType;
            existingInvestigation.Priority = investigation.Priority;

            // Only Administrators can change officer assignments and review status.
            if (isAdministrator)
            {
                existingInvestigation.InvestigatingOfficerId =
                    investigation.InvestigatingOfficerId;

                existingInvestigation.IsReviewed = investigation.IsReviewed;

                var selectedOfficerIds = (teamOfficerIds ?? Array.Empty<int>())
                    .Distinct()
                    .Where(id => id != investigation.InvestigatingOfficerId)
                    .ToArray();

                var existingTeam = await _context.InvestigationOfficers
                    .Where(io => io.InvestigationId == investigation.Id)
                    .ToListAsync();

                // Remove team members no longer selected.
                var officersToRemove = existingTeam
                    .Where(io => !selectedOfficerIds.Contains(io.PoliceOfficerId))
                    .ToList();

                _context.InvestigationOfficers.RemoveRange(officersToRemove);

                var existingOfficerIds = existingTeam
                    .Select(io => io.PoliceOfficerId)
                    .ToHashSet();

                // Add newly selected team members.
                foreach (int officerId in selectedOfficerIds)
                {
                    if (!existingOfficerIds.Contains(officerId))
                    {
                        _context.InvestigationOfficers.Add(
                            new InvestigationOfficer
                            {
                                InvestigationId = investigation.Id,
                                PoliceOfficerId = officerId,
                                TeamRole = "Team Member",
                                AssignedDate = DateTime.Now
                            });
                    }
                }
            }

            await _context.SaveChangesAsync();

            return true;
        }

        // Soft delete an investigation.
        // The record remains in the database for audit and recovery.
        public async Task<bool> SoftDeleteAsync(int id)
        {
            var investigation = await _context.Investigations
                .FirstOrDefaultAsync(i => i.Id == id);

            if (investigation == null)
            {
                return false;
            }

            investigation.IsDeleted = true;

            await _context.SaveChangesAsync();

            return true;
        }

        // Restore an archived investigation.
        public async Task<bool> RestoreAsync(int id)
        {
            var investigation = await _context.Investigations
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(i => i.Id == id);

            if (investigation == null || !investigation.IsDeleted)
            {
                return false;
            }

            investigation.IsDeleted = false;

            await _context.SaveChangesAsync();

            return true;
        }

        // Retrieve investigations for the administrator.
        // If an officer ID is provided, show cases where that officer
        // is either the lead officer or an assigned team member.
        public async Task<IEnumerable<Investigation>>
            GetForAdministratorAsync(int? officerId)
        {
            var investigations = _context.Investigations
                .Include(i => i.InvestigatingOfficer)
                .AsQueryable();

            if (officerId.HasValue)
            {
                investigations = investigations.Where(i =>
                    i.InvestigatingOfficerId == officerId.Value ||
                    _context.InvestigationOfficers.Any(io =>
                        io.InvestigationId == i.Id &&
                        io.PoliceOfficerId == officerId.Value));
            }

            return await investigations
                .OrderByDescending(i => i.DateCreated)
                .ToListAsync();
        }

        // Retrieve only investigations assigned to the specified officer,
        // either as the lead officer or as a team member.
        public async Task<IEnumerable<Investigation>>
            GetForOfficerAsync(int officerId)
        {
            return await _context.Investigations
                .Include(i => i.InvestigatingOfficer)
                .Where(i =>
                    i.InvestigatingOfficerId == officerId ||
                    _context.InvestigationOfficers.Any(io =>
                        io.InvestigationId == i.Id &&
                        io.PoliceOfficerId == officerId))
                .OrderByDescending(i => i.DateCreated)
                .ToListAsync();
        }

        // Retrieve police officers for investigation assignments and dropdowns.
        public async Task<IEnumerable<PoliceOfficer>> GetAllPoliceOfficersAsync()
        {
            return await _context.PoliceOfficers
                .AsNoTracking()
                .Where(o => o.EmploymentStatus == "Active")
                .OrderBy(o => o.Name)
                .ToListAsync();
        }
    }
}