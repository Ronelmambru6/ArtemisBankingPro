using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.Annotations;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace ArtemisBankingPro.WebApi.Extensions;

public static class SwaggerExtensions
{
    private const string BearerScheme = "Bearer";

    /// <summary>Swagger con anotaciones y botón Authorize para el JWT (Authorization: Bearer {token}).</summary>
    public static IServiceCollection AddSwaggerDocumentation(this IServiceCollection services)
    {
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Artemis Banking Pro API",
                Version = "v1",
                Description = "API de Artemis Banking Pro: usuarios, préstamos, tarjetas, cuentas de ahorro, comercios y Hermes Pay."
            });

            options.EnableAnnotations();

            options.AddSecurityDefinition(BearerScheme, new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Description = "Escriba únicamente el token JWT obtenido en POST /account/login.",
                In = ParameterLocation.Header,
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT"
            });

            options.OperationFilter<AuthorizeOperationFilter>();
        });

        return services;
    }

    public static IApplicationBuilder UseSwaggerDocumentation(this IApplicationBuilder app)
    {
        app.UseSwagger();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "Artemis Banking Pro API v1");
            options.DocumentTitle = "Artemis Banking Pro API";
        });

        return app;
    }

    /// <summary>Marca con el candado solo los endpoints protegidos y documenta sus respuestas 401/403.</summary>
    private sealed class AuthorizeOperationFilter : IOperationFilter
    {
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            var metadata = context.ApiDescription.ActionDescriptor.EndpointMetadata;
            var requiresAuth = metadata.OfType<IAuthorizeData>().Any()
                               && !metadata.OfType<IAllowAnonymous>().Any();
            if (!requiresAuth)
                return;

            operation.Responses.TryAdd("401", new OpenApiResponse { Description = "No tiene autorización para acceder a este recurso." });
            operation.Responses.TryAdd("403", new OpenApiResponse { Description = "Acceso denegado. No tiene permisos para utilizar este recurso." });

            operation.Security.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = BearerScheme }
                }] = Array.Empty<string>()
            });
        }
    }
}
