using ArtemisBankingPro.Core.Application.Dtos.Transaction;
using AutoMapper;

namespace ArtemisBankingPro.Core.Application.Mappings;

public class TransactionMappingProfile : Profile
{
    public TransactionMappingProfile()
    {
        CreateMap<Domain.Entities.Transaction, TransactionDto>();
    }
}
