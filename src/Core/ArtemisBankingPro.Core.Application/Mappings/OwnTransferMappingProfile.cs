using System.Globalization;
using ArtemisBankingPro.Core.Application.Dtos.OwnTransfer;
using ArtemisBankingPro.Core.Application.ViewModels.OwnTransfer;
using AutoMapper;

namespace ArtemisBankingPro.Core.Application.Mappings;

public class OwnTransferMappingProfile : Profile
{
    public OwnTransferMappingProfile()
    {
        CreateMap<OwnTransferAccountDto, OwnTransferAccountOptionViewModel>()
            .ForMember(d => d.Text, o => o.MapFrom(s =>
                $"{s.Number} · Balance RD$ {s.Balance.ToString("N2", CultureInfo.InvariantCulture)}"));

        CreateMap<OwnTransferPreviewDto, OwnTransferConfirmationViewModel>();
    }
}
