using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.ViewModels;

namespace VeterinerKlinik.Controllers;

public class HomeController : Controller
{
    private readonly UygulamaDbContext _db;

    public HomeController(UygulamaDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Ana Sayfa";
        var model = new AnaSayfaVM
        {
            Hizmetler = await _db.Hizmetler.Include(h => h.Klinik).OrderBy(h => h.Ad).ToListAsync(),
            Hekimler = await _db.Hekimler.Include(h => h.Klinik).OrderBy(h => h.AdSoyad).ToListAsync(),
            SonHayvan = SonHayvaniGetir()
        };
        return View(model);
    }

    // Oturumda duran ad, ancak bu kullanıcıya aitse gösterilir.
    private string? SonHayvaniGetir()
    {
        var sahip = HttpContext.Session.GetString("SonHayvanSahip");
        var ben = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(sahip) || sahip != ben)
            return null;
        return HttpContext.Session.GetString("SonHayvan");
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
