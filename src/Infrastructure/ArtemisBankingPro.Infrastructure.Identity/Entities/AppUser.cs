using Microsoft.AspNetCore.Identity;

namespace ArtemisBankingPro.Infrastructure.Identity.Entities;

public class AppUser : IdentityUser
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;

    /// <summary>Cédula. Se guarda como texto para no perder ceros iniciales.</summary>
    public string Identification { get; set; } = string.Empty;

    /// <summary>Los usuarios creados desde el sistema inician inactivos; los de seeding, activos.</summary>
    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public string FullName => $"{FirstName} {LastName}";
}
