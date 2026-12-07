using ArtemisBankingPro.Core.Application.Dtos.Loan;
using AutoMapper;

namespace ArtemisBankingPro.Core.Application.Mappings;

public class LoanMappingProfile : Profile
{
    public LoanMappingProfile()
    {
        CreateMap<Domain.Entities.LoanInstallment, LoanInstallmentDto>();

        CreateMap<Domain.Entities.Loan, LoanDto>()
            .ForMember(d => d.Installments, o => o.MapFrom(s => s.Installments.OrderBy(i => i.Number)));
    }
}
