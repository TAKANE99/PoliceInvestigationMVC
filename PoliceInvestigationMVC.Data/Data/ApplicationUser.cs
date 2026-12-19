using Microsoft.AspNetCore.Identity;
using PoliceInvestigationMVC.Models;

namespace PoliceInvestigationMVC.Data;

// Extends the default Identity user with station information.
public class ApplicationUser : IdentityUser
{
    // Identifies the station managed by this administrator.
    // Null for users who are not station administrators.
    public int? StationId { get; set; }

    public PoliceStation? Station { get; set; }
}