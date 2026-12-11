using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers;

// Rapor sayfası tabloyu kendisi basmaz; jQuery ile /api/rapor/hizmetler ucunu çağırır.
[Authorize(Roles = Roller.Admin)]
public class RaporController : Controller
{
    public IActionResult Index()
    {
        ViewData["Title"] = "Hizmet raporu";
        return View();
    }
}
