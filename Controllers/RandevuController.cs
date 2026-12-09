using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;
using VeterinerKlinik.ViewModels;

namespace VeterinerKlinik.Controllers;

[Authorize]
public class RandevuController : Controller
{
    private readonly UygulamaDbContext _db;
    private readonly RandevuServisi _servis;
    private readonly ErisimServisi _erisim;

    public RandevuController(UygulamaDbContext db, RandevuServisi servis, ErisimServisi erisim)
    {
        _db = db;
        _servis = servis;
        _erisim = erisim;
    }

    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Randevularım";
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        IQueryable<Randevu> sorgu = _db.Randevular
            .Include(r => r.Hayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Hekim);

        if (!User.IsInRole(Roller.Admin))
            sorgu = sorgu.Where(r => r.Hayvan!.SahipId == id);

        var liste = await sorgu.OrderByDescending(r => r.Baslangic).ToListAsync();
        return View(liste);
    }

    public async Task<IActionResult> Detay(int id)
    {
        if (!await _erisim.RandevuyuGorebilir(User, id))
            return NotFound();

        var randevu = await _db.Randevular
            .Include(r => r.Hayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Hekim)
            .FirstAsync(r => r.Id == id);
        ViewData["Title"] = "Randevu";
        return View(randevu);
    }

    [HttpGet]
    public async Task<IActionResult> Olustur()
    {
        if (!User.IsInRole(Roller.Uye) && !User.IsInRole(Roller.Admin))
            return Forbid();

        ViewData["Title"] = "Randevu al";
        var girdi = new RandevuFormVM { Tarih = DateOnly.FromDateTime(DateTime.Today.AddDays(1)) };
        await ListeleriDoldur(girdi);
        return View(girdi);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur(RandevuFormVM girdi)
    {
        if (!User.IsInRole(Roller.Uye) && !User.IsInRole(Roller.Admin))
            return Forbid();

        ViewData["Title"] = "Randevu al";
        if (!ModelState.IsValid)
        {
            await ListeleriDoldur(girdi);
            return View(girdi);
        }

        var id = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var sonuc = await _servis.Olustur(
            id,
            User.IsInRole(Roller.Admin),
            girdi.HayvanId!.Value,
            girdi.HizmetId!.Value,
            girdi.HekimId!.Value,
            girdi.Baslangic!.Value);

        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
            await ListeleriDoldur(girdi);
            return View(girdi);
        }

        TempData["Mesaj"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Detay), new { id = sonuc.OlusanId });
    }

    private async Task ListeleriDoldur(RandevuFormVM girdi)
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        IQueryable<EvcilHayvan> hayvanlar = _db.Hayvanlar;
        if (!User.IsInRole(Roller.Admin))
            hayvanlar = hayvanlar.Where(h => h.SahipId == id);

        girdi.Hayvanlar = await hayvanlar.OrderBy(h => h.Ad)
            .Select(h => new SelectListItem { Value = h.Id.ToString(), Text = h.Ad + " (" + h.Tur + ")" })
            .ToListAsync();
        girdi.Hizmetler = await _db.Hizmetler.OrderBy(h => h.Ad)
            .Select(h => new SelectListItem { Value = h.Id.ToString(), Text = h.Ad + " — " + h.SureDakika + " dk" })
            .ToListAsync();
    }
}
