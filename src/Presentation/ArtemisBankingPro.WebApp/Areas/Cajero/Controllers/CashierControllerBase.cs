using System.Security.Claims;
using ArtemisBankingPro.Core.Application.Dtos.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtemisBankingPro.WebApp.Areas.Cajero.Controllers;

/// <summary>Base de los controladores del área del cajero: solo rol Cajero.</summary>
[Area("Cajero")]
[Authorize(Roles = "Cajero")]
public abstract class CashierControllerBase : Controller
{
    protected string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    /// <summary>Éxito, y si el correo falló, un aviso informativo (la operación no se revierte).</summary>
    protected void SetSuccessMessages(OperationResultDto result)
    {
        TempData["SuccessMessage"] = result.Message;
        if (result.Error is not null)
            TempData["WarningMessage"] = result.Error;
    }
}
