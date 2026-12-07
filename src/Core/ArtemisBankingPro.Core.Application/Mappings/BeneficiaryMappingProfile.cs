using ArtemisBankingPro.Core.Application.Dtos.Beneficiary;
using AutoMapper;

namespace ArtemisBankingPro.Core.Application.Mappings;

public class BeneficiaryMappingProfile : Profile
{
    public BeneficiaryMappingProfile()
    {
        CreateMap<Domain.Entities.Beneficiary, BeneficiaryDto>()
            .ForMember(d => d.AccountNumber, o => o.MapFrom(s => s.SavingsAccount.Number))
            .ForMember(d => d.AccountOwnerId, o => o.MapFrom(s => s.SavingsAccount.UserId))
            .ForMember(d => d.AccountStatus, o => o.MapFrom(s => s.SavingsAccount.Status));
    }
}
