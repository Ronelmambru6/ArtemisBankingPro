using ArtemisBankingPro.Core.Application.Dtos.ClientProducts;
using ArtemisBankingPro.Core.Application.Dtos.SavingsAccounts;
using ArtemisBankingPro.Core.Application.Helpers;
using ArtemisBankingPro.Core.Application.ViewModels.ClientProducts;
using AutoMapper;

namespace ArtemisBankingPro.Core.Application.Mappings;

public class ClientProductMappingProfile : Profile
{
    public ClientProductMappingProfile()
    {
        CreateMap<SavingsAccountDto, ClientAccountViewModel>()
            .ForMember(d => d.Type, o => o.MapFrom(s => s.Type.ToLabel()));

        CreateMap<ClientLoanDto, ClientLoanViewModel>();

        CreateMap<ClientCreditCardDto, ClientCreditCardViewModel>()
            .ForMember(d => d.MaskedNumber, o => o.MapFrom(s => EnumLabels.MaskCardNumber(s.Number)))
            .ForMember(d => d.Expiration, o => o.MapFrom(s => s.ExpirationDate.ToExpirationLabel()));

        CreateMap<ClientProductsDto, ClientHomeViewModel>();

        CreateMap<LoanInstallmentDto, LoanInstallmentViewModel>()
            .ForMember(d => d.Status, o => o.MapFrom(s => s.Status.ToLabel()));
        CreateMap<ClientLoanDetailDto, ClientLoanDetailViewModel>();

        CreateMap<CardConsumptionDto, CardConsumptionViewModel>()
            .ForMember(d => d.Commerce, o => o.MapFrom(s => s.IsCashAdvance ? "AVANCE" : s.CommerceName ?? "—"))
            .ForMember(d => d.Status, o => o.MapFrom(s => s.Status.ToLabel()));
        CreateMap<ClientCreditCardDetailDto, ClientCreditCardDetailViewModel>();
    }
}
