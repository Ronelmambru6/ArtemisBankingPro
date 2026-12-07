using ArtemisBankingPro.Core.Application;
using ArtemisBankingPro.Infrastructure.Identity;
using ArtemisBankingPro.Infrastructure.Persistence;
using ArtemisBankingPro.Infrastructure.Shared;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseAbpSerilog("webapi");

builder.Services.AddControllers();
builder.Services.AddOpenApi();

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

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// Cuando se agregue la autenticación JWT (UseAuthentication), debe ir antes de UseLogEnrichment
// para que el usuario y el rol aparezcan en los logs.
app.UseLogEnrichment();
app.UseAuthorization();

app.MapControllers();

await app.RunAsync();
