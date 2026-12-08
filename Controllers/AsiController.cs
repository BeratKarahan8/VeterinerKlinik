using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;
using VeterinerKlinik.ViewModels;

namespace VeterinerKlinik.Controllers;

// Aşı kayıtları. Görme yetkisi hayvanın kendisiyle aynı kurala bağlı.
[Authorize]
public class AsiController : Controller
{
    private readonly UygulamaDbContext _db;
    private readonly ErisimServisi _erisim;

    public AsiController(UygulamaDbContext db, ErisimServisi erisim)
    {
        _db = db;
        _erisim = erisim;
    }

    [HttpGet]
    public async Task<IActionResult> Ekle(int hayvanId)
    {
        if (!await _erisim.HayvaniGorebilir(User, hayvanId))
            return NotFound();

        var hayvan = await _db.Hayvanlar.FindAsync(hayvanId);
        ViewData["Title"] = "Aşı ekle";
        return View("Form", new AsiFormVM { HayvanId = hayvanId, HayvanAdi = hayvan!.Ad });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(AsiFormVM girdi)
    {
        if (!await _erisim.HayvaniGorebilir(User, girdi.HayvanId))
            return NotFound();
        if (!ModelState.IsValid)
        {
            ViewData["Title"] = "Aşı ekle";
            return View("Form", girdi);
        }

        _db.AsiKayitlari.Add(new AsiKaydi
        {
            HayvanId = girdi.HayvanId,
            AsiAdi = girdi.AsiAdi!.Trim(),
            YapildigiTarih = girdi.YapildigiTarih!.Value,
            SonrakiDozTarihi = girdi.SonrakiDozTarihi
        });
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Aşı kaydı eklendi.";
        return RedirectToAction("Detay", "Hayvan", new { id = girdi.HayvanId });
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var kayit = await _db.AsiKayitlari.Include(a => a.Hayvan).FirstOrDefaultAsync(a => a.Id == id);
        if (kayit == null || !await _erisim.HayvaniGorebilir(User, kayit.HayvanId))
            return NotFound();

        ViewData["Title"] = "Aşı düzenle";
        return View("Form", new AsiFormVM
        {
            Id = kayit.Id,
            HayvanId = kayit.HayvanId,
            HayvanAdi = kayit.Hayvan?.Ad ?? "",
            AsiAdi = kayit.AsiAdi,
            YapildigiTarih = kayit.YapildigiTarih,
            SonrakiDozTarihi = kayit.SonrakiDozTarihi
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, AsiFormVM girdi)
    {
        var kayit = await _db.AsiKayitlari.FindAsync(id);
        if (kayit == null || !await _erisim.HayvaniGorebilir(User, kayit.HayvanId))
            return NotFound();
        if (!ModelState.IsValid)
        {
            ViewData["Title"] = "Aşı düzenle";
            return View("Form", girdi);
        }

        kayit.AsiAdi = girdi.AsiAdi!.Trim();
        kayit.YapildigiTarih = girdi.YapildigiTarih!.Value;
        kayit.SonrakiDozTarihi = girdi.SonrakiDozTarihi;
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Aşı kaydı güncellendi.";
        return RedirectToAction("Detay", "Hayvan", new { id = kayit.HayvanId });
    }

    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var kayit = await _db.AsiKayitlari.Include(a => a.Hayvan).FirstOrDefaultAsync(a => a.Id == id);
        if (kayit == null || !await _erisim.HayvaniGorebilir(User, kayit.HayvanId))
            return NotFound();

        return View("Sil", new SilOnayVM
        {
            Id = id,
            Baslik = "Aşı kaydını sil",
            Aciklama = $"{kayit.Hayvan?.Ad} / {kayit.AsiAdi} silinsin mi?",
            Controller = "Asi",
            DonusAdresi = Url.Action("Detay", "Hayvan", new { id = kayit.HayvanId })!
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(SilOnayVM girdi)
    {
        var kayit = await _db.AsiKayitlari.FindAsync(girdi.Id);
        if (kayit == null || !await _erisim.HayvaniGorebilir(User, kayit.HayvanId))
            return NotFound();

        var hayvanId = kayit.HayvanId;
        _db.AsiKayitlari.Remove(kayit);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Aşı kaydı silindi.";
        return RedirectToAction("Detay", "Hayvan", new { id = hayvanId });
    }
}
