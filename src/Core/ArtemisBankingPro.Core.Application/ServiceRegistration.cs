using System.Reflection;
using ArtemisBankingPro.Core.Application.Behaviors;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Application.Services;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace ArtemisBankingPro.Core.Application;

public static class ServiceRegistration
{
    public static IServiceCollection AddApplicationLayer(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        services.AddAutoMapper(assembly);
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(assembly);
            cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });
        services.AddValidatorsFromAssembly(assembly);

        services.AddScoped(typeof(IGenericService<,,>), typeof(GenericService<,,>));

        services.AddScoped<IAdminDashboardService, AdminDashboardService>();
        services.AddScoped<IAdminUserService, AdminUserService>();
        services.AddScoped<IAdminSavingsAccountService, AdminSavingsAccountService>();
        services.AddScoped<IAdminLoanService, AdminLoanService>();
        services.AddScoped<IAdminCreditCardService, AdminCreditCardService>();
        services.AddScoped<ICashierService, CashierService>();
        services.AddScoped<IThirdPartyTransferService, ThirdPartyTransferService>();
        services.AddScoped<IBeneficiaryService, BeneficiaryService>();
        services.AddScoped<ICashAdvanceService, CashAdvanceService>();
        services.AddScoped<IClientProductService, ClientProductService>();

        return services;
    }
}
