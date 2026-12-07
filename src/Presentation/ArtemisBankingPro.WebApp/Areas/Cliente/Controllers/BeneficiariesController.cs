using System.Security.Claims;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Application.ViewModels.Beneficiaries;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtemisBankingPro.WebApp.Areas.Cliente.Controllers;

[Area("Cliente")]
[Authorize(Roles = "Cliente")]
public class BeneficiariesController(IBeneficiaryService beneficiaryService, IMapper mapper) : Controller
{
    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index()
    {
        var beneficiaries = await beneficiaryService.GetBeneficiariesAsync(CurrentUserId);
        return View(mapper.Map<List<BeneficiaryListItemViewModel>>(beneficiaries));
    }

    [HttpGet]
    public IActionResult Add() => View(new AddBeneficiaryViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(AddBeneficiaryViewModel viewModel)
    {
        if (!ModelState.IsValid)
            return View(viewModel);

        var result = await beneficiaryService.AddAsync(CurrentUserId, viewModel.AccountNumber);
        if (!result.Success)
        {
            ModelState.AddModelError(nameof(viewModel.AccountNumber), result.Error!);
            return View(viewModel);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await beneficiaryService.RemoveAsync(CurrentUserId, id);
        if (result.Success)
            TempData["SuccessMessage"] = result.Message;
        else
            TempData["ErrorMessage"] = result.Error;

        return RedirectToAction(nameof(Index));
    }
}
