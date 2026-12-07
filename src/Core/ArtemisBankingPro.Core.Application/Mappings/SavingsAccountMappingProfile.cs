using ArtemisBankingPro.Core.Application.Dtos.SavingsAccount;
using AutoMapper;

namespace ArtemisBankingPro.Core.Application.Mappings;

public class SavingsAccountMappingProfile : Profile
{
    public SavingsAccountMappingProfile()
    {
        CreateMap<Domain.Entities.SavingsAccount, SavingsAccountDto>();
    }
}
