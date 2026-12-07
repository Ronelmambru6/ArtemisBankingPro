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

    public static string ToLabel(this InstallmentStatus status) => status switch
    {
        InstallmentStatus.Paid => "Pagada",
        InstallmentStatus.PartiallyPaid => "Parcialmente pagada",
        _ => "Pendiente"
    };

    public static string ToLabel(this LoanStatus status) =>
        status == LoanStatus.Active ? "Activo" : "Completado";

    public static string ToLabel(this CreditCardStatus status) =>
        status == CreditCardStatus.Active ? "Activa" : "Cancelada";

    public static string ToLabel(this ConsumptionStatus status) =>
        status == ConsumptionStatus.Approved ? "APROBADO" : "RECHAZADO";

    /// <summary>"**** **** **** 1234": nunca se muestra el número completo.</summary>
    public static string MaskCardNumber(string number) =>
        $"**** **** **** {(number.Length >= 4 ? number[^4..] : number)}";

    /// <summary>Formato MM/AA.</summary>
    public static string ToExpirationLabel(this DateTime date) => date.ToString("MM/yy");
}
