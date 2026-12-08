namespace ArtemisBankingPro.Core.Application.Dtos.Users;

/// <summary>Qué dato único ya está registrado en otro usuario.</summary>
public enum UserConflict
{
    None,
    Identification,
    Email,
    UserName
}
