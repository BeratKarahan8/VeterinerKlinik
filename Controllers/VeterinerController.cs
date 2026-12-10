using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;
using VeterinerKlinik.ViewModels;

namespace VeterinerKlinik.Controllers;

// Hekimin kendi randevularını onayladığı, reddettiği ve not girdiği panel.
[Authorize(Roles = Roller.Veteriner + "," + Roller.Admin)]
public class VeterinerController : Controller
{
    private readonly UygulamaDbContext _db;
    private readonly ErisimServisi _erisim;

    public VeterinerController(UygulamaDbContext db, ErisimServisi erisim)
    {
        _db = db;
        _erisim = erisim;
    }

    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Hekim paneli";
        var sorgu = _db.Randevular
            .Include(r => r.Hayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Hekim)
            .AsQueryable();

        if (!User.IsInRole(Roller.Admin))
        {
            var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
            sorgu = sorgu.Where(r => r.Hekim!.KullaniciId == id);
        }

        var liste = await sorgu.OrderBy(r => r.Baslangic).ToListAsync();
        return View(liste);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id)
    {
        if (!await _erisim.RandevuyuYonetebilir(User, id))
            return NotFound();

        var randevu = await _db.Randevular.FindAsync(id);
        if (randevu!.Durum != RandevuDurumu.Bekliyor)
        {
            TempData["Hata"] = "Yalnızca bekleyen randevu onaylanır.";
            return RedirectToAction(nameof(Index));
        }

        randevu.Durum = RandevuDurumu.Onaylandi;
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Randevu onaylandı.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Reddet(int id)
    {
        if (!await _erisim.RandevuyuYonetebilir(User, id))
            return NotFound();

        var randevu = await RandevuOzeti(id);
        ViewData["Title"] = "Randevuyu reddet";
        return View(new ReddetVM { Id = id, Ozet = randevu });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(ReddetVM girdi)
    {
        if (!await _erisim.RandevuyuYonetebilir(User, girdi.Id))
            return NotFound();
        if (!ModelState.IsValid)
        {
            girdi.Ozet = await RandevuOzeti(girdi.Id);
            return View(girdi);
        }

        var randevu = await _db.Randevular.FindAsync(girdi.Id);
        if (randevu!.Durum is RandevuDurumu.Tamamlandi or RandevuDurumu.Reddedildi)
        {
            TempData["Hata"] = "Bu randevu artık reddedilemez.";
            return RedirectToAction(nameof(Index));
        }

        randevu.Durum = RandevuDurumu.Reddedildi;
        randevu.RedNedeni = girdi.Neden!.Trim();
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Randevu reddedildi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Tamamla(int id)
    {
        if (!await _erisim.RandevuyuYonetebilir(User, id))
            return NotFound();

        ViewData["Title"] = "Muayene notu";
        return View(new TamamlaVM { Id = id, Ozet = await RandevuOzeti(id) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Tamamla(TamamlaVM girdi)
    {
        if (!await _erisim.RandevuyuYonetebilir(User, girdi.Id))
            return NotFound();
        if (!ModelState.IsValid)
        {
            girdi.Ozet = await RandevuOzeti(girdi.Id);
            return View(girdi);
        }

        var randevu = await _db.Randevular.FindAsync(girdi.Id);
        if (randevu!.Durum != RandevuDurumu.Onaylandi)
        {
            TempData["Hata"] = "Not girmek için randevu önce onaylı olmalıdır.";
            return RedirectToAction(nameof(Index));
        }

        randevu.Durum = RandevuDurumu.Tamamlandi;
        randevu.MuayeneNotu = girdi.Not!.Trim();
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Muayene notu kaydedildi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<string> RandevuOzeti(int id)
    {
        var r = await _db.Randevular.Include(x => x.Hayvan).Include(x => x.Hizmet).FirstAsync(x => x.Id == id);
        return $"{r.Hayvan?.Ad} — {r.Hizmet?.Ad} — {r.Baslangic:dd.MM.yyyy HH:mm}";
    }
}
