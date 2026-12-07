using System.Globalization;
using ArtemisBankingPro.Core.Application.Dtos.Api;
using ArtemisBankingPro.Core.Application.Dtos.CreditCard;
using ArtemisBankingPro.Core.Application.Dtos.SavingsAccounts;
using ArtemisBankingPro.Core.Application.Helpers;
using AutoMapper;

namespace ArtemisBankingPro.Core.Application.Mappings;

/// <summary>Respuestas de la Web API para tarjetas de crédito y cuentas de ahorro.</summary>
public class ApiCardsAndAccountsMappingProfile : Profile
{
    public ApiCardsAndAccountsMappingProfile()
    {
        CreateMap<CreditCardListItemDto, CreditCardApiDto>()
            .ForMember(d => d.Id, o => o.MapFrom(s => s.Id.ToString(CultureInfo.InvariantCulture)))
            .ForMember(d => d.MaskedCardNumber, o => o.MapFrom(s => "************" + s.LastFourDigits))
            .ForMember(d => d.ClientId, o => o.MapFrom(s => s.UserId))
            .ForMember(d => d.ClientFullName, o => o.MapFrom(s => s.ClientName))
            .ForMember(d => d.AvailableCredit, o => o.MapFrom(s => s.CreditLimit - s.Debt))
            .ForMember(d => d.CurrentDebt, o => o.MapFrom(s => s.Debt))
            .ForMember(d => d.ExpirationDate, o => o.MapFrom(s => s.ExpirationDate.ToString("MM/yy", CultureInfo.InvariantCulture)))
            .ForMember(d => d.Status, o => o.MapFrom(s => s.Status.ToLabel()));

        CreateMap<CreditCardListItemDto, CreditCardDetailApiDto>()
            .ForMember(d => d.Id, o => o.MapFrom(s => s.Id.ToString(CultureInfo.InvariantCulture)))
            .ForMember(d => d.MaskedCardNumber, o => o.MapFrom(s => "************" + s.LastFourDigits))
            .ForMember(d => d.ClientId, o => o.MapFrom(s => s.UserId))
            .ForMember(d => d.ClientFullName, o => o.MapFrom(s => s.ClientName))
            .ForMember(d => d.AvailableCredit, o => o.MapFrom(s => s.CreditLimit - s.Debt))
            .ForMember(d => d.CurrentDebt, o => o.MapFrom(s => s.Debt))
            .ForMember(d => d.ExpirationDate, o => o.MapFrom(s => s.ExpirationDate.ToString("MM/yy", CultureInfo.InvariantCulture)))
            .ForMember(d => d.Status, o => o.MapFrom(s => s.Status.ToLabel()))
            .ForMember(d => d.Consumptions, o => o.Ignore());

        CreateMap<CardConsumptionRowDto, CardConsumptionApiDto>()
            .ForMember(d => d.Id, o => o.MapFrom(s => s.Id.ToString(CultureInfo.InvariantCulture)))
            .ForMember(d => d.Date, o => o.MapFrom(s => s.CreatedAt))
            .ForMember(d => d.CommerceName, o => o.MapFrom(s => s.IsCashAdvance ? "AVANCE" : s.CommerceName ?? "—"))
            .ForMember(d => d.Status, o => o.MapFrom(s => s.Status.ToLabel()));

        CreateMap<SavingsAccountDto, SavingsAccountApiDto>()
            .ForMember(d => d.Id, o => o.MapFrom(s => s.Id.ToString(CultureInfo.InvariantCulture)))
            .ForMember(d => d.AccountNumber, o => o.MapFrom(s => s.Number))
            .ForMember(d => d.ClientId, o => o.MapFrom(s => s.UserId))
            .ForMember(d => d.ClientFullName, o => o.MapFrom(s => s.ClientName))
            .ForMember(d => d.Identification, o => o.Ignore())
            .ForMember(d => d.Type, o => o.MapFrom(s => s.Type.ToLabel()))
            .ForMember(d => d.Status, o => o.MapFrom(s => s.Status.ToLabel()));

        CreateMap<AccountTransactionDto, AccountTransactionApiDto>()
            .ForMember(d => d.Id, o => o.MapFrom(s => s.Id.ToString(CultureInfo.InvariantCulture)))
            .ForMember(d => d.Date, o => o.MapFrom(s => s.CreatedAt))
            .ForMember(d => d.TransactionType, o => o.MapFrom(s => s.Type.ToLabel()))
            .ForMember(d => d.Status, o => o.MapFrom(s => s.Status.ToLabel()));
    }
}
