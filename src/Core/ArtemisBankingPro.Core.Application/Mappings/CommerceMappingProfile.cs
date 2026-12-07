using ArtemisBankingPro.Core.Application.Dtos.Commerce;
using AutoMapper;

namespace ArtemisBankingPro.Core.Application.Mappings;

public class CommerceMappingProfile : Profile
{
    public CommerceMappingProfile()
    {
        CreateMap<Domain.Entities.Commerce, CommerceDto>();
    }
}
