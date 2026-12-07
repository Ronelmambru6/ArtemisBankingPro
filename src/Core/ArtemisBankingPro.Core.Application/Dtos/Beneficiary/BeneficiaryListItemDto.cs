namespace ArtemisBankingPro.Core.Application.Dtos.Beneficiary;

/// <summary>Fila del listado: nombre y apellido del propietario de la cuenta beneficiaria.</summary>
public class BeneficiaryListItemDto
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string AccountNumber { get; set; } = string.Empty;
}
