using ArtemisBankingPro.Core.Application.Dtos.CreditCard;
using AutoMapper;

namespace ArtemisBankingPro.Core.Application.Mappings;

public class CreditCardMappingProfile : Profile
{
    public CreditCardMappingProfile()
    {
        CreateMap<Domain.Entities.CardConsumption, CardConsumptionDto>()
            .ForMember(d => d.CommerceName, o => o.MapFrom(s => s.Commerce != null ? s.Commerce.Name : null));

        // El CVC (hash) y el número completo no se copian al DTO.
        CreateMap<Domain.Entities.CreditCard, CreditCardDto>()
            .ForMember(d => d.MaskedNumber, o => o.MapFrom(s => "**** **** **** " + s.LastFourDigits))
            .ForMember(d => d.ExpirationDisplay, o => o.MapFrom(s => s.ExpirationDate.ToString("MM/yy")))
            .ForMember(d => d.Consumptions, o => o.MapFrom(s => s.Consumptions.OrderByDescending(c => c.CreatedAt)));
    }
}
