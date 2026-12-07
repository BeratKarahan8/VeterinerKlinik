using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.ViewModels;

namespace VeterinerKlinik.Controllers;

// Hekim listesi herkese açık. Hesap açma ve müsaitlik yalnızca admin.
public class HekimController : Controller
{
    private readonly UygulamaDbContext _db;
    private readonly UserManager<Kullanici> _kullanicilar;

    public HekimController(UygulamaDbContext db, UserManager<Kullanici> kullanicilar)
    {
        _db = db;
        _kullanicilar = kullanicilar;
    }

    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Hekimler";
        var liste = await _db.Hekimler
            .Include(h => h.Klinik)
            .Include(h => h.Hizmetler)
            .OrderBy(h => h.AdSoyad)
            .ToListAsync();
        return View(liste);
    }

    public async Task<IActionResult> Detay(int id)
    {
        var hekim = await _db.Hekimler
            .Include(h => h.Klinik)
            .Include(h => h.Hizmetler)
            .Include(h => h.Musaitlikler)
            .FirstOrDefaultAsync(h => h.Id == id);
        if (hekim == null)
            return NotFound();

        ViewData["Title"] = hekim.AdSoyad;
        return View(hekim);
    }

    [Authorize(Roles = Roller.Admin)]
    [HttpGet]
    public async Task<IActionResult> Ekle()
    {
        ViewData["Title"] = "Hekim ekle";
        var girdi = new HekimFormVM { YeniKayit = true };
        await SecenekleriDoldur(girdi);
        return View("Form", girdi);
    }

    [Authorize(Roles = Roller.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(HekimFormVM girdi)
    {
        ViewData["Title"] = "Hekim ekle";
        girdi.YeniKayit = true;
        if (string.IsNullOrWhiteSpace(girdi.Parola))
            ModelState.AddModelError(nameof(girdi.Parola), "Yeni hekim için parola zorunludur.");

        if (!ModelState.IsValid)
        {
            await SecenekleriDoldur(girdi);
            return View("Form", girdi);
        }

        var kullanici = new Kullanici
        {
            UserName = girdi.Eposta,
            Email = girdi.Eposta,
            AdSoyad = girdi.AdSoyad!.Trim(),
            EmailConfirmed = true,
            McpAnahtari = Guid.NewGuid().ToString("D")
        };
        var sonuc = await _kullanicilar.CreateAsync(kullanici, girdi.Parola!);
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError(string.Empty, hata.Code is "DuplicateUserName" or "DuplicateEmail"
                    ? "Bu e-posta ile zaten bir hesap var."
                    : hata.Description);
            await SecenekleriDoldur(girdi);
            return View("Form", girdi);
        }

        await _kullanicilar.AddToRoleAsync(kullanici, Roller.Veteriner);

        var hekim = new Hekim
        {
            KlinikId = girdi.KlinikId!.Value,
            KullaniciId = kullanici.Id,
            AdSoyad = girdi.AdSoyad!.Trim(),
            Uzmanlik = girdi.Uzmanlik!.Trim()
        };
        await HizmetleriBagla(hekim, girdi.HizmetIdleri);
        _db.Hekimler.Add(hekim);
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Hekim ve giriş hesabı oluşturuldu. Müsaitlik saatini detay sayfasından ekleyin.";
        return RedirectToAction(nameof(Detay), new { id = hekim.Id });
    }

    [Authorize(Roles = Roller.Admin)]
    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var hekim = await _db.Hekimler.Include(h => h.Kullanici).Include(h => h.Hizmetler)
            .FirstOrDefaultAsync(h => h.Id == id);
        if (hekim == null)
            return NotFound();

        ViewData["Title"] = "Hekim düzenle";
        var girdi = new HekimFormVM
        {
            Id = hekim.Id,
            KlinikId = hekim.KlinikId,
            AdSoyad = hekim.AdSoyad,
            Uzmanlik = hekim.Uzmanlik,
            Eposta = hekim.Kullanici?.Email,
            HizmetIdleri = hekim.Hizmetler.Select(h => h.Id).ToList()
        };
        await SecenekleriDoldur(girdi);
        return View("Form", girdi);
    }

    [Authorize(Roles = Roller.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, HekimFormVM girdi)
    {
        ViewData["Title"] = "Hekim düzenle";
        var hekim = await _db.Hekimler.Include(h => h.Hizmetler).FirstOrDefaultAsync(h => h.Id == id);
        if (hekim == null)
            return NotFound();
        if (!ModelState.IsValid)
        {
            await SecenekleriDoldur(girdi);
            return View("Form", girdi);
        }

        var kullanici = await _kullanicilar.FindByIdAsync(hekim.KullaniciId);
        if (kullanici == null)
            return NotFound();

        kullanici.Email = girdi.Eposta;
        kullanici.UserName = girdi.Eposta;
        kullanici.AdSoyad = girdi.AdSoyad!.Trim();
        var guncelle = await _kullanicilar.UpdateAsync(kullanici);
        if (!guncelle.Succeeded)
        {
            foreach (var hata in guncelle.Errors)
                ModelState.AddModelError(string.Empty, hata.Description);
            await SecenekleriDoldur(girdi);
            return View("Form", girdi);
        }

        if (!string.IsNullOrWhiteSpace(girdi.Parola))
        {
            var token = await _kullanicilar.GeneratePasswordResetTokenAsync(kullanici);
            var parola = await _kullanicilar.ResetPasswordAsync(kullanici, token, girdi.Parola);
            if (!parola.Succeeded)
            {
                foreach (var hata in parola.Errors)
                    ModelState.AddModelError(nameof(girdi.Parola), hata.Description);
                await SecenekleriDoldur(girdi);
                return View("Form", girdi);
            }
        }

        hekim.KlinikId = girdi.KlinikId!.Value;
        hekim.AdSoyad = girdi.AdSoyad!.Trim();
        hekim.Uzmanlik = girdi.Uzmanlik!.Trim();
        hekim.Hizmetler.Clear();
        await HizmetleriBagla(hekim, girdi.HizmetIdleri);
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Hekim güncellendi.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    [Authorize(Roles = Roller.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikEkle(MusaitlikFormVM girdi)
    {
        if (!await _db.Hekimler.AnyAsync(h => h.Id == girdi.HekimId))
            return NotFound();

        if (!ModelState.IsValid)
        {
            TempData["Hata"] = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Detay), new { id = girdi.HekimId });
        }

        var varMi = await _db.Musaitlikler.AnyAsync(m => m.HekimId == girdi.HekimId && m.HaftaninGunu == girdi.HaftaninGunu);
        if (varMi)
        {
            TempData["Hata"] = "Bu gün için müsaitlik zaten var. Önce onu silin.";
            return RedirectToAction(nameof(Detay), new { id = girdi.HekimId });
        }

        _db.Musaitlikler.Add(new Musaitlik
        {
            HekimId = girdi.HekimId,
            HaftaninGunu = girdi.HaftaninGunu,
            Baslangic = girdi.Baslangic,
            Bitis = girdi.Bitis
        });
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Müsaitlik eklendi.";
        return RedirectToAction(nameof(Detay), new { id = girdi.HekimId });
    }

    [Authorize(Roles = Roller.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikSil(int id)
    {
        var satir = await _db.Musaitlikler.FindAsync(id);
        if (satir == null)
            return NotFound();

        var hekimId = satir.HekimId;
        _db.Musaitlikler.Remove(satir);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Müsaitlik silindi.";
        return RedirectToAction(nameof(Detay), new { id = hekimId });
    }

    [Authorize(Roles = Roller.Admin)]
    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var hekim = await _db.Hekimler.FindAsync(id);
        if (hekim == null)
            return NotFound();

        return View("Sil", new SilOnayVM
        {
            Id = id,
            Baslik = "Hekimi sil",
            Aciklama = $"{hekim.AdSoyad} ve giriş hesabı silinsin mi? Randevusu varsa silinmez.",
            Controller = "Hekim",
            DonusAdresi = Url.Action(nameof(Index))!
        });
    }

    [Authorize(Roles = Roller.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(SilOnayVM girdi)
    {
        var hekim = await _db.Hekimler.FindAsync(girdi.Id);
        if (hekim == null)
            return NotFound();

        if (await _db.Randevular.AnyAsync(r => r.HekimId == hekim.Id))
        {
            TempData["Hata"] = "Bu hekimin randevusu var, silinemez.";
            return RedirectToAction(nameof(Index));
        }

        var kullanici = await _kullanicilar.FindByIdAsync(hekim.KullaniciId);
        _db.Hekimler.Remove(hekim);
        await _db.SaveChangesAsync();
        if (kullanici != null)
            await _kullanicilar.DeleteAsync(kullanici);

        TempData["Mesaj"] = "Hekim silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task SecenekleriDoldur(HekimFormVM girdi)
    {
        girdi.Klinikler = await _db.Klinikler.OrderBy(k => k.Ad)
            .Select(k => new SelectListItem { Value = k.Id.ToString(), Text = k.Ad })
            .ToListAsync();
        girdi.HizmetSecenekleri = await _db.Hizmetler.OrderBy(h => h.Ad)
            .Select(h => new SelectListItem { Value = h.Id.ToString(), Text = h.Ad + " (" + h.SureDakika + " dk)" })
            .ToListAsync();
    }

    private async Task HizmetleriBagla(Hekim hekim, List<int> idler)
    {
        var hizmetler = await _db.Hizmetler.Where(h => idler.Contains(h.Id)).ToListAsync();
        foreach (var hizmet in hizmetler)
            hekim.Hizmetler.Add(hizmet);
    }
}
