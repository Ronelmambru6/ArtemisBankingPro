using System.Diagnostics;
using ArtemisBankingPro.Core.Domain.Constants;
using ArtemisBankingPro.Core.Domain.Enums;
using ArtemisBankingPro.WebApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtemisBankingPro.WebApp.Controllers;

[AllowAnonymous]
public class HomeController(ILogger<HomeController> logger) : Controller
{
    private static readonly string[] WebRoles =
        [nameof(Roles.Administrador), nameof(Roles.Cajero), nameof(Roles.Cliente)];

    /// <summary>No hay página pública: el Login decide (o envía al Home del rol si ya hay sesión).</summary>
    public IActionResult Index() => RedirectToAction("Index", "Login");

    /// <summary>Pantalla de Acceso denegado: usuario autenticado en una sección que no es de su rol.</summary>
    public IActionResult AccessDenied(string? returnUrl)
    {
        var role = User.Identity?.IsAuthenticated == true ? WebRoles.FirstOrDefault(User.IsInRole) : null;

        if (User.Identity?.IsAuthenticated == true)
            logger.LogWarning("Acceso denegado: {UserName} intentó acceder a {Path}", User.Identity.Name, returnUrl);

        // Enlace de regreso: Home del rol, o Login si no hay sesión.
        ViewData["HomeUrl"] = role is not null
            ? Url.Action("Index", "Home", new { area = role })
            : Url.Action("Index", "Login", new { area = "" });
        ViewData["Message"] = SecurityMessages.AccessDenied;

        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
