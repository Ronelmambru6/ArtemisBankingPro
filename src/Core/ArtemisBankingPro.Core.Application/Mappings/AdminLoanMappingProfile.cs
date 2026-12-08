using ArtemisBankingPro.Core.Application.Dtos.Loan;
using ArtemisBankingPro.Core.Application.Helpers;
using ArtemisBankingPro.Core.Application.ViewModels.Loans;
using ArtemisBankingPro.Core.Domain.Enums;
using AutoMapper;

namespace ArtemisBankingPro.Core.Application.Mappings;

public class AdminLoanMappingProfile : Profile
{
    public AdminLoanMappingProfile()
    {
        CreateMap<LoanListItemDto, LoanListItemViewModel>()
            .ForMember(d => d.Status, o => o.MapFrom(s => s.Status.ToLabel()))
            .ForMember(d => d.ClientStatus, o => o.MapFrom(s => s.IsInArrears ? "En mora" : "Al día"))
            .ForMember(d => d.CanEdit, o => o.MapFrom(s => s.Status == LoanStatus.Active));

        CreateMap<LoanInstallmentDto, LoanInstallmentViewModel>()
            .ForMember(d => d.Status, o => o.MapFrom(s => s.Status.ToLabel()));

        CreateMap<LoanDetailDto, LoanDetailViewModel>()
            .ForMember(d => d.Number, o => o.MapFrom(s => s.Loan.Number))
            .ForMember(d => d.ClientName, o => o.MapFrom(s => s.Loan.ClientName))
            .ForMember(d => d.Amount, o => o.MapFrom(s => s.Loan.Amount))
            .ForMember(d => d.AnnualInterestRate, o => o.MapFrom(s => s.Loan.AnnualInterestRate))
            .ForMember(d => d.TermInMonths, o => o.MapFrom(s => s.Loan.TermInMonths))
            .ForMember(d => d.Status, o => o.MapFrom(s => s.Loan.Status.ToLabel()));

        CreateMap<LoanListItemDto, EditLoanRateViewModel>();

        CreateMap<AssignLoanViewModel, AssignLoanDto>();

        CreateMap<AssignLoanViewModel, LoanRiskViewModel>()
            .ForMember(d => d.Message, o => o.Ignore())
            .ForMember(d => d.AverageDebt, o => o.Ignore())
            .ForMember(d => d.CurrentDebt, o => o.Ignore())
            .ForMember(d => d.ProjectedDebt, o => o.Ignore());

        CreateMap<LoanRiskDto, LoanRiskViewModel>()
            .ForMember(d => d.ClientId, o => o.Ignore())
            .ForMember(d => d.ClientName, o => o.Ignore())
            .ForMember(d => d.ClientIdentification, o => o.Ignore())
            .ForMember(d => d.TermInMonths, o => o.Ignore())
            .ForMember(d => d.Amount, o => o.Ignore())
            .ForMember(d => d.AnnualInterestRate, o => o.Ignore());

        CreateMap<LoanRiskViewModel, AssignLoanDto>();
    }
}
