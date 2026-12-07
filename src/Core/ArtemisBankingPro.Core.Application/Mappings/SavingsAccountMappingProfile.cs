using ArtemisBankingPro.Core.Application.Dtos.SavingsAccounts;
using ArtemisBankingPro.Core.Application.Helpers;
using ArtemisBankingPro.Core.Application.ViewModels.SavingsAccounts;
using ArtemisBankingPro.Core.Domain.Enums;
using AutoMapper;

namespace ArtemisBankingPro.Core.Application.Mappings;

public class SavingsAccountMappingProfile : Profile
{
    public SavingsAccountMappingProfile()
    {
        CreateMap<SavingsAccountDto, SavingsAccountListItemViewModel>()
            .ForMember(d => d.Type, o => o.MapFrom(s => s.Type.ToLabel()))
            .ForMember(d => d.Status, o => o.MapFrom(s => s.Status.ToLabel()))
            .ForMember(d => d.CanCancel, o => o.MapFrom(s =>
                s.Type == AccountType.Secondary && s.Status == SavingsAccountStatus.Active));

        CreateMap<SavingsAccountDto, CancelSavingsAccountViewModel>();

        CreateMap<AccountTransactionDto, AccountTransactionViewModel>()
            .ForMember(d => d.Type, o => o.MapFrom(s => s.Type.ToLabel()))
            .ForMember(d => d.Status, o => o.MapFrom(s => s.Status.ToLabel()));

        CreateMap<SavingsAccountDetailDto, SavingsAccountDetailViewModel>()
            .ForMember(d => d.Number, o => o.MapFrom(s => s.Account.Number))
            .ForMember(d => d.ClientName, o => o.MapFrom(s => s.Account.ClientName))
            .ForMember(d => d.Balance, o => o.MapFrom(s => s.Account.Balance))
            .ForMember(d => d.Type, o => o.MapFrom(s => s.Account.Type.ToLabel()))
            .ForMember(d => d.Status, o => o.MapFrom(s => s.Account.Status.ToLabel()));

        CreateMap<ClientWithDebtDto, ClientOptionViewModel>();
    }
}
