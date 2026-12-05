using ArtemisBankingPro.Core.Application.Dtos.Account;
using ArtemisBankingPro.Core.Application.ViewModels.Account;
using AutoMapper;

namespace ArtemisBankingPro.Core.Application.Mappings;

public class AccountMappingProfile : Profile
{
    public AccountMappingProfile()
    {
        CreateMap<LoginViewModel, LoginRequestDto>();

        CreateMap<ForgotPasswordViewModel, ForgotPasswordRequestDto>()
            .ForMember(d => d.ResetPasswordUrl, o => o.Ignore()); // Lo arma el controlador

        CreateMap<ResetPasswordViewModel, ResetPasswordRequestDto>();
    }
}
