using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Models;
using VeterinerKlinik.ViewModels;

namespace VeterinerKlinik.Controllers;

// Giriş, kayıt ve çıkış işlemleri
public class HesapController : Controller
{
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;
    private readonly SignInManager<Kullanici> _girisYoneticisi;

    public HesapController(UserManager<Kullanici> kullaniciYoneticisi, SignInManager<Kullanici> girisYoneticisi)
    {
        _kullaniciYoneticisi = kullaniciYoneticisi;
        _girisYoneticisi = girisYoneticisi;
    }

    [HttpGet]
    public IActionResult Giris(string? donusAdresi = null)
    {
        // Giriş yaptıktan sonra kullanıcıyı geldiği sayfaya geri göndermek için saklıyoruz
        ViewData["DonusAdresi"] = donusAdresi;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisVM girdi, string? donusAdresi = null)
    {
        ViewData["DonusAdresi"] = donusAdresi;

        if (!ModelState.IsValid)
            return View(girdi);

        // Kullanıcı adı olarak e-postayı kullanıyoruz
        var sonuc = await _girisYoneticisi.PasswordSignInAsync(girdi.Eposta!, girdi.Parola!, girdi.BeniHatirla, lockoutOnFailure: false);

        if (!sonuc.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "E-posta veya parola hatalı.");
            return View(girdi);
        }

        // Dönüş adresi sadece kendi sitemizin içindeyse oraya git (başka siteye yönlendirme saldırısı olmasın)
        // Başka hesaptan kalan "son hayvan" bu kullanıcıda görünmesin.
        HttpContext.Session.Remove("SonHayvan");
        HttpContext.Session.Remove("SonHayvanSahip");

        if (!string.IsNullOrEmpty(donusAdresi) && Url.IsLocalUrl(donusAdresi))
            return Redirect(donusAdresi);

        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Kayit()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitVM girdi)
    {
        if (!ModelState.IsValid)
            return View(girdi);

        var kullanici = new Kullanici
        {
            UserName = girdi.Eposta,
            Email = girdi.Eposta,
            AdSoyad = girdi.AdSoyad!,
            PhoneNumber = girdi.Telefon,
            McpAnahtari = Guid.NewGuid().ToString("D")
        };

        var sonuc = await _kullaniciYoneticisi.CreateAsync(kullanici, girdi.Parola!);

        if (!sonuc.Succeeded)
        {
            // Identity'nin verdiği hataları (ör. e-posta zaten kayıtlı) forma ekle
            foreach (var hata in sonuc.Errors)
            {
                if (hata.Code == "DuplicateUserName" || hata.Code == "DuplicateEmail")
                    ModelState.AddModelError(nameof(KayitVM.Eposta), "Bu e-posta ile zaten bir hesap var.");
                else
                    ModelState.AddModelError(string.Empty, hata.Description);
            }
            return View(girdi);
        }

        // Kayıt olan herkes hayvan sahibi (Uye) rolünde başlar
        await _kullaniciYoneticisi.AddToRoleAsync(kullanici, Roller.Uye);
        await _girisYoneticisi.SignInAsync(kullanici, isPersistent: false);

        TempData["Mesaj"] = "Kaydınız oluşturuldu, hoş geldiniz!";
        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> Cikis()
    {
        HttpContext.Session.Remove("SonHayvan");
        HttpContext.Session.Remove("SonHayvanSahip");
        await _girisYoneticisi.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    // Yetkisi olmayan bir sayfaya girmeye çalışınca buraya düşer (403)
    public IActionResult ErisimEngellendi()
    {
        return View();
    }

    // MCP anahtarını yalnızca kendi sahibine gösterir.
    [Authorize]
    public async Task<IActionResult> Profil()
    {
        var kullanici = await _kullaniciYoneticisi.GetUserAsync(User);
        if (kullanici == null)
            return Challenge();

        if (string.IsNullOrEmpty(kullanici.McpAnahtari))
        {
            kullanici.McpAnahtari = Guid.NewGuid().ToString("D");
            await _kullaniciYoneticisi.UpdateAsync(kullanici);
        }

        ViewData["Title"] = "Profilim";
        return View(kullanici);
    }
}
