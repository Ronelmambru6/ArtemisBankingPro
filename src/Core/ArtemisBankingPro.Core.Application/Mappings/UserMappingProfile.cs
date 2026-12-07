using ArtemisBankingPro.Core.Application.Dtos.Users;
using ArtemisBankingPro.Core.Application.ViewModels.Users;
using AutoMapper;

namespace ArtemisBankingPro.Core.Application.Mappings;

public class UserMappingProfile : Profile
{
    public UserMappingProfile()
    {
        CreateMap<UserDto, UserListItemViewModel>();
        CreateMap<UserDto, ChangeUserStatusViewModel>();
        CreateMap<UserDto, EditUserViewModel>()
            .ForMember(d => d.Password, o => o.Ignore())
            .ForMember(d => d.ConfirmPassword, o => o.Ignore())
            .ForMember(d => d.AdditionalAmount, o => o.Ignore());

        CreateMap<CreateUserViewModel, CreateUserDto>();
        CreateMap<EditUserViewModel, UpdateUserDto>();
    }
}
