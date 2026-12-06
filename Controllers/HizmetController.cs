using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.ViewModels;

namespace VeterinerKlinik.Controllers;

// Hizmet listesini herkes görebilir. Ekleme ve silme admin işidir.
public class HizmetController : Controller
{
    private readonly UygulamaDbContext _db;

    public HizmetController(UygulamaDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Hizmetler";
        var liste = await _db.Hizmetler.Include(h => h.Klinik).OrderBy(h => h.Ad).ToListAsync();
        return View(liste);
    }

    [Authorize(Roles = Roller.Admin)]
    [HttpGet]
    public async Task<IActionResult> Ekle()
    {
        ViewData["Title"] = "Hizmet ekle";
        var girdi = new HizmetFormVM();
        await KlinikleriDoldur(girdi);
        return View("Form", girdi);
    }

    [Authorize(Roles = Roller.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(HizmetFormVM girdi)
    {
        ViewData["Title"] = "Hizmet ekle";
        if (!ModelState.IsValid)
        {
            await KlinikleriDoldur(girdi);
            return View("Form", girdi);
        }

        _db.Hizmetler.Add(new Hizmet
        {
            KlinikId = girdi.KlinikId!.Value,
            Ad = girdi.Ad!.Trim(),
            Aciklama = girdi.Aciklama?.Trim(),
            SureDakika = girdi.SureDakika!.Value,
            Ucret = girdi.Ucret!.Value
        });
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Hizmet eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roller.Admin)]
    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet == null)
            return NotFound();

        ViewData["Title"] = "Hizmet düzenle";
        var girdi = new HizmetFormVM
        {
            Id = hizmet.Id,
            KlinikId = hizmet.KlinikId,
            Ad = hizmet.Ad,
            Aciklama = hizmet.Aciklama,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret
        };
        await KlinikleriDoldur(girdi);
        return View("Form", girdi);
    }

    [Authorize(Roles = Roller.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, HizmetFormVM girdi)
    {
        ViewData["Title"] = "Hizmet düzenle";
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet == null)
            return NotFound();
        if (!ModelState.IsValid)
        {
            await KlinikleriDoldur(girdi);
            return View("Form", girdi);
        }

        hizmet.KlinikId = girdi.KlinikId!.Value;
        hizmet.Ad = girdi.Ad!.Trim();
        hizmet.Aciklama = girdi.Aciklama?.Trim();
        hizmet.SureDakika = girdi.SureDakika!.Value;
        hizmet.Ucret = girdi.Ucret!.Value;
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Hizmet güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roller.Admin)]
    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet == null)
            return NotFound();

        return View("Sil", new SilOnayVM
        {
            Id = id,
            Baslik = "Hizmeti sil",
            Aciklama = $"\"{hizmet.Ad}\" silinsin mi? Randevusu varsa silinmez.",
            Controller = "Hizmet",
            DonusAdresi = Url.Action(nameof(Index))!
        });
    }

    [Authorize(Roles = Roller.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(SilOnayVM girdi)
    {
        var hizmet = await _db.Hizmetler.FindAsync(girdi.Id);
        if (hizmet == null)
            return NotFound();

        if (await _db.Randevular.AnyAsync(r => r.HizmetId == hizmet.Id))
        {
            TempData["Hata"] = "Bu hizmete ait randevu var, silinemez.";
            return RedirectToAction(nameof(Index));
        }

        _db.Hizmetler.Remove(hizmet);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Hizmet silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task KlinikleriDoldur(HizmetFormVM girdi)
    {
        girdi.Klinikler = await _db.Klinikler
            .OrderBy(k => k.Ad)
            .Select(k => new SelectListItem { Value = k.Id.ToString(), Text = k.Ad })
            .ToListAsync();
    }
}
