namespace ArtemisBankingPro.Core.Domain.Constants;

/// <summary>
/// Ids fijos de los usuarios creados por seeding. Permiten que Persistence cree
/// sus datos iniciales (cuentas principales, comercio demo) sin depender de Identity.
/// </summary>
public static class DefaultUserIds
{
    public const string Admin = "a1b2c3d4-0001-4000-8000-000000000001";
    public const string Cashier = "a1b2c3d4-0002-4000-8000-000000000002";
    public const string Client = "a1b2c3d4-0003-4000-8000-000000000003";
    public const string Commerce = "a1b2c3d4-0004-4000-8000-000000000004";
}
