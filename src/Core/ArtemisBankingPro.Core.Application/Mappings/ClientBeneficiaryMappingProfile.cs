using ArtemisBankingPro.Core.Application.Dtos.Beneficiary;
using ArtemisBankingPro.Core.Application.ViewModels.Beneficiaries;
using AutoMapper;

namespace ArtemisBankingPro.Core.Application.Mappings;

public class ClientBeneficiaryMappingProfile : Profile
{
    public ClientBeneficiaryMappingProfile()
    {
        CreateMap<BeneficiaryListItemDto, BeneficiaryListItemViewModel>();
    }
}
