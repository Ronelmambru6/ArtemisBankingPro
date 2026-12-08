using ArtemisBankingPro.Core.Application.Dtos.CreditCard;
using ArtemisBankingPro.Core.Application.Helpers;
using ArtemisBankingPro.Core.Application.ViewModels.CreditCards;
using ArtemisBankingPro.Core.Domain.Enums;
using AutoMapper;

namespace ArtemisBankingPro.Core.Application.Mappings;

public class AdminCreditCardMappingProfile : Profile
{
    public AdminCreditCardMappingProfile()
    {
        CreateMap<CreditCardListItemDto, CreditCardListItemViewModel>()
            .ForMember(d => d.MaskedNumber, o => o.MapFrom(s => EnumLabels.MaskCardNumber(s.LastFourDigits)))
            .ForMember(d => d.Expiration, o => o.MapFrom(s => s.ExpirationDate.ToExpirationLabel()))
            .ForMember(d => d.Status, o => o.MapFrom(s => s.Status.ToLabel()))
            .ForMember(d => d.CanModify, o => o.MapFrom(s => s.Status == CreditCardStatus.Active));

        CreateMap<CardConsumptionRowDto, CardConsumptionRowViewModel>()
            .ForMember(d => d.Commerce, o => o.MapFrom(s => s.IsCashAdvance ? "AVANCE" : (s.CommerceName ?? "—")))
            .ForMember(d => d.Status, o => o.MapFrom(s => s.Status.ToLabel()));

        CreateMap<CreditCardDetailDto, CreditCardDetailViewModel>()
            .ForMember(d => d.MaskedNumber, o => o.MapFrom(s => EnumLabels.MaskCardNumber(s.Card.LastFourDigits)))
            .ForMember(d => d.ClientName, o => o.MapFrom(s => s.Card.ClientName))
            .ForMember(d => d.CreditLimit, o => o.MapFrom(s => s.Card.CreditLimit))
            .ForMember(d => d.Debt, o => o.MapFrom(s => s.Card.Debt))
            .ForMember(d => d.Expiration, o => o.MapFrom(s => s.Card.ExpirationDate.ToExpirationLabel()))
            .ForMember(d => d.Status, o => o.MapFrom(s => s.Card.Status.ToLabel()));

        CreateMap<CreditCardListItemDto, EditCreditCardViewModel>()
            .ForMember(d => d.MaskedNumber, o => o.MapFrom(s => EnumLabels.MaskCardNumber(s.LastFourDigits)))
            .ForMember(d => d.CurrentDebt, o => o.MapFrom(s => s.Debt));

        CreateMap<CreditCardListItemDto, CancelCreditCardViewModel>()
            .ForMember(d => d.ConfirmationMessage, o => o.MapFrom(s =>
                "¿Está seguro que desea cancelar la tarjeta " + s.LastFourDigits + "?"));
    }
}
