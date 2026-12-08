using System.Security.Claims;
using ArtemisBankingPro.Core.Application.Dtos.Users;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Application.ViewModels.Users;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtemisBankingPro.WebApp.Areas.Administrador.Controllers;

[Area("Administrador")]
[Authorize(Roles = "Administrador")]
public class UsersController(IAdminUserService adminUserService, IMapper mapper) : Controller
{
    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> Index(string? role, int page = 1)
    {
        if (role is not null && !CreateUserViewModel.AllowedRoles.Contains(role))
            role = null;

        var result = await adminUserService.GetUsersAsync(role, page);

        return View(new UserIndexViewModel
        {
            Users = mapper.Map<List<UserListItemViewModel>>(result.Data),
            SelectedRole = role,
            Page = result.Page,
            TotalPages = result.TotalPages,
            TotalRecords = result.TotalRecords,
            CurrentUserId = CurrentUserId
        });
    }

    [HttpGet]
    public IActionResult Create() => View(new CreateUserViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateUserViewModel viewModel)
    {
        if (!ModelState.IsValid)
            return View(viewModel);

        var dto = mapper.Map<CreateUserDto>(viewModel);
        if (dto.Role != "Cliente")
            dto.InitialAmount = null; // El monto inicial solo aplica a clientes

        // La pantalla de activación es parte del issue #6 (LoginController.ActivateAccount).
        var activationUrl = Url.Action("ActivateAccount", "Login", new { area = "" }, Request.Scheme)!;

        var result = await adminUserService.CreateAsync(dto, CurrentUserId, activationUrl);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            viewModel.Password = viewModel.ConfirmPassword = string.Empty;
            return View(viewModel);
        }

        SetMessages(result.Message, result.Error);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        var result = await adminUserService.GetForEditAsync(id, CurrentUserId);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        return View(mapper.Map<EditUserViewModel>(result.Data));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditUserViewModel viewModel)
    {
        if (!ModelState.IsValid)
            return View(viewModel);

        var result = await adminUserService.UpdateAsync(mapper.Map<UpdateUserDto>(viewModel), CurrentUserId);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            viewModel.Password = viewModel.ConfirmPassword = null;
            return View(viewModel);
        }

        SetMessages(result.Message, result.Error);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> ChangeStatus(string id)
    {
        var result = await adminUserService.GetForStatusChangeAsync(id, CurrentUserId);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        return View(mapper.Map<ChangeUserStatusViewModel>(result.Data));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [ActionName("ChangeStatus")]
    public async Task<IActionResult> ChangeStatusConfirmed(string id)
    {
        var result = await adminUserService.ChangeStatusAsync(id, CurrentUserId);
        SetMessages(result.Success ? result.Message : null, result.Error);
        return RedirectToAction(nameof(Index));
    }

    private void SetMessages(string? success, string? error)
    {
        if (!string.IsNullOrEmpty(success)) TempData["SuccessMessage"] = success;
        if (!string.IsNullOrEmpty(error)) TempData["ErrorMessage"] = error;
    }
}
