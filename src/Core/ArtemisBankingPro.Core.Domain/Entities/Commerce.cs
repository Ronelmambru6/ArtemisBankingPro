using ArtemisBankingPro.Core.Domain.Common;

namespace ArtemisBankingPro.Core.Domain.Entities;

public class Commerce : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string Rnc { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    /// <summary>Único usuario con rol Comercio asociado (en Identity). Null hasta que se cree.</summary>
    public string? UserId { get; set; }

    /// <summary>Administrador que registró el comercio.</summary>
    public string CreatedByUserId { get; set; } = string.Empty;

    public ICollection<CardConsumption> Consumptions { get; set; } = [];
}
