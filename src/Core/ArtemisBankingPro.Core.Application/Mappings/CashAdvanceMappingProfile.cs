using System.Globalization;
using ArtemisBankingPro.Core.Application.Dtos.CashAdvance;
using ArtemisBankingPro.Core.Application.ViewModels.CashAdvance;
using AutoMapper;

namespace ArtemisBankingPro.Core.Application.Mappings;

public class CashAdvanceMappingProfile : Profile
{
    public CashAdvanceMappingProfile()
    {
        // Solo los últimos 4 dígitos de la tarjeta; el número completo nunca se muestra.
        CreateMap<CashAdvanceCardDto, CashAdvanceOptionViewModel>()
            .ForMember(d => d.Text, o => o.MapFrom(s =>
                $"Tarjeta terminada en {s.LastFour} · Disponible RD$ {s.AvailableCredit.ToString("N2", CultureInfo.InvariantCulture)}"));

        CreateMap<CashAdvanceAccountDto, CashAdvanceOptionViewModel>()
            .ForMember(d => d.Text, o => o.MapFrom(s =>
                $"{s.Number} · Balance RD$ {s.Balance.ToString("N2", CultureInfo.InvariantCulture)}"));
    }
}
