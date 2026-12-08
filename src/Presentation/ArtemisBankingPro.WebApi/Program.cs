using ArtemisBankingPro.Core.Application;
using ArtemisBankingPro.Infrastructure.Identity;
using ArtemisBankingPro.Infrastructure.Persistence;
using ArtemisBankingPro.Infrastructure.Shared;
using ArtemisBankingPro.WebApi.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseAbpSerilog("webapi");

builder.Services.AddControllers(options =>
    // Las validaciones las hace el ValidationBehavior (FluentValidation) con los mensajes del documento.
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true);
builder.Services.AddSwaggerDocumentation();

builder.Services.AddApplicationLayer();
builder.Services.AddPersistenceLayer(builder.Configuration);
builder.Services.AddIdentityLayer(builder.Configuration);
builder.Services.AddSharedLayer(builder.Configuration);
builder.Services.AddGlobalExceptionHandler();

var app = builder.Build();

// Correlación, errores en Problem Details (RFC 7807) y registro de solicitudes con Serilog.
app.UseGlobalErrorHandling();

await app.Services.RunIdentitySeedsAsync();
await app.Services.RunPersistenceSeedsAsync();

app.UseSwaggerDocumentation();

app.UseHttpsRedirection();

// UseAuthentication va antes de UseLogEnrichment para que el usuario y el rol aparezcan en los logs.
app.UseAuthentication();
app.UseLogEnrichment();
app.UseAuthorization();

app.MapControllers();

await app.RunAsync();
