using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.ViewModels;

namespace VeterinerKlinik.Controllers;

// Klinik tanımları yalnızca admin içindir.
[Authorize(Roles = Roller.Admin)]
public class KlinikController : Controller
{
    private readonly UygulamaDbContext _db;

    public KlinikController(UygulamaDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Klinikler";
        var liste = await _db.Klinikler.OrderBy(k => k.Ad).ToListAsync();
        return View(liste);
    }

    [HttpGet]
    public IActionResult Ekle()
    {
        ViewData["Title"] = "Klinik ekle";
        return View("Form", new KlinikFormVM());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(KlinikFormVM girdi)
    {
        ViewData["Title"] = "Klinik ekle";
        if (!ModelState.IsValid)
            return View("Form", girdi);

        _db.Klinikler.Add(new Klinik
        {
            Ad = girdi.Ad!.Trim(),
            Adres = girdi.Adres!.Trim(),
            Telefon = girdi.Telefon!.Trim(),
            Acilis = girdi.Acilis,
            Kapanis = girdi.Kapanis
        });
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Klinik eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var klinik = await _db.Klinikler.FindAsync(id);
        if (klinik == null)
            return NotFound();

        ViewData["Title"] = "Klinik düzenle";
        return View("Form", new KlinikFormVM
        {
            Id = klinik.Id,
            Ad = klinik.Ad,
            Adres = klinik.Adres,
            Telefon = klinik.Telefon,
            Acilis = klinik.Acilis,
            Kapanis = klinik.Kapanis
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, KlinikFormVM girdi)
    {
        ViewData["Title"] = "Klinik düzenle";
        var klinik = await _db.Klinikler.FindAsync(id);
        if (klinik == null)
            return NotFound();
        if (!ModelState.IsValid)
            return View("Form", girdi);

        klinik.Ad = girdi.Ad!.Trim();
        klinik.Adres = girdi.Adres!.Trim();
        klinik.Telefon = girdi.Telefon!.Trim();
        klinik.Acilis = girdi.Acilis;
        klinik.Kapanis = girdi.Kapanis;
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Klinik güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var klinik = await _db.Klinikler.FindAsync(id);
        if (klinik == null)
            return NotFound();

        return View("Sil", new SilOnayVM
        {
            Id = id,
            Baslik = "Kliniği sil",
            Aciklama = $"\"{klinik.Ad}\" silinsin mi? Bağlı hizmet veya hekim varsa silinmez.",
            Controller = "Klinik",
            DonusAdresi = Url.Action(nameof(Index))!
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(SilOnayVM girdi)
    {
        var klinik = await _db.Klinikler.FindAsync(girdi.Id);
        if (klinik == null)
            return NotFound();

        var bagli = await _db.Hizmetler.AnyAsync(h => h.KlinikId == klinik.Id)
                    || await _db.Hekimler.AnyAsync(h => h.KlinikId == klinik.Id);
        if (bagli)
        {
            TempData["Hata"] = "Bu kliniğe bağlı hizmet veya hekim var. Önce onları silin.";
            return RedirectToAction(nameof(Index));
        }

        _db.Klinikler.Remove(klinik);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Klinik silindi.";
        return RedirectToAction(nameof(Index));
    }
}
