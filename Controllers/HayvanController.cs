using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;
using VeterinerKlinik.ViewModels;

namespace VeterinerKlinik.Controllers;

// Evcil hayvan kayıtları. Üye yalnızca kendininkini görür.
[Authorize]
public class HayvanController : Controller
{
    private readonly UygulamaDbContext _db;
    private readonly ErisimServisi _erisim;
    private readonly IWebHostEnvironment _ortam;

    public HayvanController(UygulamaDbContext db, ErisimServisi erisim, IWebHostEnvironment ortam)
    {
        _db = db;
        _erisim = erisim;
        _ortam = ortam;
    }

    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Hayvanlar";
        var id = KullaniciId();
        IQueryable<EvcilHayvan> sorgu = _db.Hayvanlar.Include(h => h.Sahip);

        if (!User.IsInRole(Roller.Admin))
        {
            if (User.IsInRole(Roller.Veteriner))
            {
                var hekimId = await _db.Hekimler.Where(h => h.KullaniciId == id).Select(h => (int?)h.Id).FirstOrDefaultAsync();
                var hayvanIdleri = _db.Randevular.Where(r => r.HekimId == hekimId).Select(r => r.HayvanId);
                sorgu = sorgu.Where(h => h.SahipId == id || hayvanIdleri.Contains(h.Id));
            }
            else
            {
                sorgu = sorgu.Where(h => h.SahipId == id);
            }
        }

        return View(await sorgu.OrderBy(h => h.Ad).ToListAsync());
    }

    public async Task<IActionResult> Detay(int id)
    {
        if (!await _erisim.HayvaniGorebilir(User, id))
            return NotFound();

        var hayvan = await _db.Hayvanlar
            .Include(h => h.Sahip)
            .Include(h => h.Asilar)
            .FirstAsync(h => h.Id == id);

        // Son bakılan hayvan oturumda durur; ana sayfa bunu hatırlatır.
        HttpContext.Session.SetString("SonHayvan", hayvan.Ad);
        HttpContext.Session.SetString("SonHayvanSahip", hayvan.SahipId);

        ViewData["Title"] = hayvan.Ad;
        return View(hayvan);
    }

    [HttpGet]
    public IActionResult Ekle()
    {
        if (!SahipVeyaAdmin())
            return Forbid();
        ViewData["Title"] = "Hayvan ekle";
        return View("Form", new HayvanFormVM());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(HayvanFormVM girdi)
    {
        if (!SahipVeyaAdmin())
            return Forbid();
        ViewData["Title"] = "Hayvan ekle";

        var fotoHata = FotoUygunMu(girdi.Fotograf);
        if (fotoHata != null)
            ModelState.AddModelError(nameof(girdi.Fotograf), fotoHata);
        if (girdi.DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
            ModelState.AddModelError(nameof(girdi.DogumTarihi), "Doğum tarihi gelecekte olamaz.");

        if (!ModelState.IsValid)
            return View("Form", girdi);

        var hayvan = new EvcilHayvan
        {
            SahipId = KullaniciId()!,
            Ad = girdi.Ad!.Trim(),
            Tur = girdi.Tur!.Trim(),
            Irk = girdi.Irk!.Trim(),
            DogumTarihi = girdi.DogumTarihi!.Value,
            Kilo = girdi.Kilo!.Value,
            FotografYolu = await FotografKaydet(girdi.Fotograf)
        };
        _db.Hayvanlar.Add(hayvan);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = $"{hayvan.Ad} kaydedildi.";
        return RedirectToAction(nameof(Detay), new { id = hayvan.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        if (!await _erisim.HayvaniGorebilir(User, id))
            return NotFound();
        if (!SahipVeyaAdmin())
            return Forbid();

        var hayvan = await _db.Hayvanlar.FirstAsync(h => h.Id == id);
        if (!User.IsInRole(Roller.Admin) && hayvan.SahipId != KullaniciId())
            return NotFound();

        ViewData["Title"] = "Hayvan düzenle";
        return View("Form", new HayvanFormVM
        {
            Id = hayvan.Id,
            Ad = hayvan.Ad,
            Tur = hayvan.Tur,
            Irk = hayvan.Irk,
            DogumTarihi = hayvan.DogumTarihi,
            Kilo = hayvan.Kilo,
            MevcutFotograf = hayvan.FotografYolu
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, HayvanFormVM girdi)
    {
        var hayvan = await _db.Hayvanlar.FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan == null)
            return NotFound();
        if (!User.IsInRole(Roller.Admin) && hayvan.SahipId != KullaniciId())
            return NotFound();

        ViewData["Title"] = "Hayvan düzenle";
        var fotoHata = FotoUygunMu(girdi.Fotograf);
        if (fotoHata != null)
            ModelState.AddModelError(nameof(girdi.Fotograf), fotoHata);
        if (girdi.DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
            ModelState.AddModelError(nameof(girdi.DogumTarihi), "Doğum tarihi gelecekte olamaz.");
        if (!ModelState.IsValid)
        {
            girdi.MevcutFotograf = hayvan.FotografYolu;
            return View("Form", girdi);
        }

        hayvan.Ad = girdi.Ad!.Trim();
        hayvan.Tur = girdi.Tur!.Trim();
        hayvan.Irk = girdi.Irk!.Trim();
        hayvan.DogumTarihi = girdi.DogumTarihi!.Value;
        hayvan.Kilo = girdi.Kilo!.Value;

        var yeniFoto = await FotografKaydet(girdi.Fotograf);
        if (yeniFoto != null)
        {
            FotografSil(hayvan.FotografYolu);
            hayvan.FotografYolu = yeniFoto;
        }

        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Hayvan bilgisi güncellendi.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var hayvan = await _db.Hayvanlar.FindAsync(id);
        if (hayvan == null || (!User.IsInRole(Roller.Admin) && hayvan.SahipId != KullaniciId()))
            return NotFound();

        return View("Sil", new SilOnayVM
        {
            Id = id,
            Baslik = "Hayvanı sil",
            Aciklama = $"{hayvan.Ad} ve aşı kayıtları silinsin mi? Randevusu varsa silinmez.",
            Controller = "Hayvan",
            DonusAdresi = Url.Action(nameof(Index))!
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(SilOnayVM girdi)
    {
        var hayvan = await _db.Hayvanlar.FindAsync(girdi.Id);
        if (hayvan == null || (!User.IsInRole(Roller.Admin) && hayvan.SahipId != KullaniciId()))
            return NotFound();

        if (await _db.Randevular.AnyAsync(r => r.HayvanId == hayvan.Id))
        {
            TempData["Hata"] = "Bu hayvanın randevusu var, silinemez.";
            return RedirectToAction(nameof(Detay), new { id = hayvan.Id });
        }

        FotografSil(hayvan.FotografYolu);
        _db.Hayvanlar.Remove(hayvan);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Hayvan silindi.";
        return RedirectToAction(nameof(Index));
    }

    private bool SahipVeyaAdmin() =>
        User.IsInRole(Roller.Admin) || User.IsInRole(Roller.Uye);

    private string? KullaniciId() => User.FindFirstValue(ClaimTypes.NameIdentifier);

    private static string? FotoUygunMu(IFormFile? dosya)
    {
        if (dosya == null || dosya.Length == 0)
            return null;
        if (dosya.Length > 2 * 1024 * 1024)
            return "Fotoğraf en fazla 2 MB olabilir.";
        var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
        if (uzanti is not ".jpg" and not ".jpeg" and not ".png" and not ".webp")
            return "Fotoğraf jpg, png veya webp olmalıdır.";
        return null;
    }

    private async Task<string?> FotografKaydet(IFormFile? dosya)
    {
        if (dosya == null || dosya.Length == 0)
            return null;
        var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
        var ad = Guid.NewGuid().ToString("N") + uzanti;
        var klasor = Path.Combine(_ortam.WebRootPath, "fotograflar");
        Directory.CreateDirectory(klasor);
        await using var akis = System.IO.File.Create(Path.Combine(klasor, ad));
        await dosya.CopyToAsync(akis);
        return "/fotograflar/" + ad;
    }

    private void FotografSil(string? yol)
    {
        if (string.IsNullOrEmpty(yol))
            return;
        var tam = Path.Combine(_ortam.WebRootPath, yol.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (System.IO.File.Exists(tam))
            System.IO.File.Delete(tam);
    }
}
