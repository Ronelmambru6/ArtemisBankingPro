using ArtemisBankingPro.Core.Domain.Enums;

namespace ArtemisBankingPro.Core.Application.Helpers;

/// <summary>Textos que se muestran en pantalla para los enums del dominio.</summary>
public static class EnumLabels
{
    public static string ToLabel(this AccountType type) =>
        type == AccountType.Principal ? "Principal" : "Secundaria";

    public static string ToLabel(this SavingsAccountStatus status) =>
        status == SavingsAccountStatus.Active ? "Activa" : "Cancelada";

    public static string ToLabel(this TransactionType type) =>
        type == TransactionType.Debit ? "DÉBITO" : "CRÉDITO";

    public static string ToLabel(this TransactionStatus status) =>
        status == TransactionStatus.Approved ? "APROBADA" : "RECHAZADA";
}
