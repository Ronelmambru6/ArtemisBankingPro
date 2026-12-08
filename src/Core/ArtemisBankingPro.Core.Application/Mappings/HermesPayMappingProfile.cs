using ArtemisBankingPro.Core.Application.Dtos.HermesPay;
using ArtemisBankingPro.Core.Domain.Enums;
using AutoMapper;

namespace ArtemisBankingPro.Core.Application.Mappings;

public class HermesPayMappingProfile : Profile
{
    public HermesPayMappingProfile()
    {
        CreateMap<HermesTransactionDto, HermesTransactionResponse>()
            .ForMember(d => d.Id, o => o.MapFrom(s => s.Id.ToString()))
            .ForMember(d => d.TransactionDate, o => o.MapFrom(s => s.CreatedAt))
            .ForMember(d => d.CardLastFourDigits, o => o.MapFrom(s => s.Origin))
            .ForMember(d => d.Status, o => o.MapFrom(s => s.Status == TransactionStatus.Approved ? "APROBADO" : "RECHAZADO"));
    }
}
