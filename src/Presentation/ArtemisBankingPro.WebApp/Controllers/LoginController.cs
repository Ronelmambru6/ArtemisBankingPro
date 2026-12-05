using ArtemisBankingPro.Core.Application.Dtos.Account;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Application.ViewModels.Account;
using ArtemisBankingPro.Core.Domain.Enums;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtemisBankingPro.WebApp.Controllers;

[AllowAnonymous]
public class LoginController(IAccountService accountService, IMapper mapper) : Controller
{
    private static readonly string[] WebRoles =
        [nameof(Roles.Administrador), nameof(Roles.Cajero), nameof(Roles.Cliente)];

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        // Si ya hay sesión, no se muestra el formulario: se envía al Home de su rol.
        if (User.Identity?.IsAuthenticated == true)
        {
            var role = WebRoles.FirstOrDefault(User.IsInRole);
            if (role is not null)
                return RedirectToRoleHome(role);

            await accountService.LogoutAsync();
        }

        return View(new LoginViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(LoginViewModel viewModel)
    {
        if (!ModelState.IsValid)
            return View(viewModel);

        var result = await accountService.LoginAsync(mapper.Map<LoginRequestDto>(viewModel));
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            viewModel.Password = string.Empty;
            return View(viewModel);
        }

        return RedirectToRoleHome(result.Role!);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await accountService.LogoutAsync();
        return RedirectToAction(nameof(Index));
    }

    // Cada rol tiene su área: /Administrador, /Cajero, /Cliente
    private IActionResult RedirectToRoleHome(string role) =>
        RedirectToAction("Index", "Home", new { area = role });
}
