using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtemisBankingPro.WebApp.Areas.Administrador.Controllers;

[Area("Administrador")]
[Authorize(Roles = "Administrador")]
public class HomeController : Controller
{
    public IActionResult Index() => View();
}
