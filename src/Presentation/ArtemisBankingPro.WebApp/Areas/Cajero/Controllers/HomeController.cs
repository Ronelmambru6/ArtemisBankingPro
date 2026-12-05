using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtemisBankingPro.WebApp.Areas.Cajero.Controllers;

[Area("Cajero")]
[Authorize(Roles = "Cajero")]
public class HomeController : Controller
{
    public IActionResult Index() => View();
}
