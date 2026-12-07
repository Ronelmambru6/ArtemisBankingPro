using ArtemisBankingPro.Core.Application.Dtos.Account;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Application.ViewModels.Account;
using ArtemisBankingPro.Core.Domain.Constants;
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

    // ---------------- Login (#5) ----------------

    [HttpGet]
    public async Task<IActionResult> Index(bool unauthorized = false)
    {
        // Si ya hay sesión, no se muestra el formulario: se envía al Home de su rol.
        if (User.Identity?.IsAuthenticated == true)
        {
            var role = WebRoles.FirstOrDefault(User.IsInRole);
            if (role is not null)
                return RedirectToRoleHome(role);

            await accountService.LogoutAsync();
        }

        // Redirigido desde una ruta protegida sin sesión (issue #8).
        if (unauthorized)
            TempData["ErrorMessage"] = SecurityMessages.NotAuthenticated;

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

    // ---------------- Restablecer contraseña (#7) ----------------

    [HttpGet]
    public IActionResult ForgotPassword() => View(new ForgotPasswordViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel viewModel)
    {
        if (!ModelState.IsValid)
            return View(viewModel);

        var request = mapper.Map<ForgotPasswordRequestDto>(viewModel);
        request.ResetPasswordUrl = Url.Action(nameof(ResetPassword), "Login", null, Request.Scheme)!;

        var result = await accountService.ForgotPasswordAsync(request);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(viewModel);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> ResetPassword(string? token)
    {
        var validation = await accountService.ValidateResetPasswordTokenAsync(token ?? string.Empty);
        if (!validation.Success)
        {
            TempData["ErrorMessage"] = validation.Error;
            return RedirectToAction(nameof(Index));
        }

        return View(new ResetPasswordViewModel { Token = token! });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel viewModel)
    {
        if (!ModelState.IsValid)
            return View(viewModel);

        var result = await accountService.ResetPasswordAsync(mapper.Map<ResetPasswordRequestDto>(viewModel));
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(viewModel);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    // ---------------- Activación de cuenta (#6) ----------------

    [HttpGet]
    public async Task<IActionResult> Activate(string? token)
    {
        var result = await accountService.ActivateAccountAsync(token ?? string.Empty);

        if (result.Success)
            TempData["SuccessMessage"] = result.Message;
        else
            TempData["ErrorMessage"] = result.Error;

        return RedirectToAction(nameof(Index));
    }

    // Cada rol tiene su área: /Administrador, /Cajero, /Cliente
    private IActionResult RedirectToRoleHome(string role) =>
        RedirectToAction("Index", "Home", new { area = role });
}
