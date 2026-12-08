using ArtemisBankingPro.Core.Application;
using ArtemisBankingPro.Infrastructure.Identity;
using ArtemisBankingPro.Infrastructure.Persistence;
using ArtemisBankingPro.Infrastructure.Shared;
using Microsoft.AspNetCore.Mvc.Authorization;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseAbpSerilog("webapp");

// Toda acción exige autenticación salvo las marcadas con [AllowAnonymous] (Login, Home, Error).
builder.Services.AddControllersWithViews(options => options.Filters.Add(new AuthorizeFilter()));

builder.Services.AddApplicationLayer(includeApiHandlers: false);
builder.Services.AddPersistenceLayer(builder.Configuration);
builder.Services.AddIdentityLayerForWebApp(builder.Configuration);
builder.Services.AddSharedLayer(builder.Configuration);
builder.Services.AddGlobalExceptionHandler();

var app = builder.Build();

await app.Services.RunIdentitySeedsAsync();
await app.Services.RunPersistenceSeedsAsync();

// Correlación, errores en Problem Details (RFC 7807) y registro de solicitudes con Serilog.
app.UseGlobalErrorHandling();

if (!app.Environment.IsDevelopment())
    app.UseHsts();

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseLogEnrichment();
app.UseAuthorization();

app.MapStaticAssets();
// Áreas por rol: /Administrador, /Cajero, /Cliente
app.MapControllerRoute(
        name: "areas",
        pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// El Login es la pantalla inicial de la aplicación.
app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Login}/{action=Index}/{id?}")
    .WithStaticAssets();

await app.RunAsync();
