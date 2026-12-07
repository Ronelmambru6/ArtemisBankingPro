using ArtemisBankingPro.Core.Application.Dtos.Cashier;
using ArtemisBankingPro.Core.Application.ViewModels.Cashier;
using AutoMapper;

namespace ArtemisBankingPro.Core.Application.Mappings;

public class CashierMappingProfile : Profile
{
    public CashierMappingProfile()
    {
        CreateMap<CashierIndicatorsDto, CashierHomeViewModel>();
        CreateMap<CashierOperationPreviewDto, CashierOperationConfirmationViewModel>();
        CreateMap<ThirdPartyTransferPreviewDto, ThirdPartyTransferConfirmationViewModel>();
    }
}
