using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services;

// "Bu kullanıcı bu kaydı görebilir mi?" sorusunun tek yeri.
// Adres çubuğundaki id değiştirilince başkasının hayvanı veya randevusu açılmaz.
public class ErisimServisi
{
    private readonly UygulamaDbContext _db;

    public ErisimServisi(UygulamaDbContext db)
    {
        _db = db;
    }

    public static string? KullaniciId(ClaimsPrincipal kullanici) =>
        kullanici.FindFirstValue(ClaimTypes.NameIdentifier);

    // Hayvan yoksa da false: dışarıya "var ama yasak" ile "yok" ayrımı sızmasın.
    public async Task<bool> HayvaniGorebilir(ClaimsPrincipal kullanici, int hayvanId)
    {
        if (kullanici.IsInRole(Roller.Admin))
            return await _db.Hayvanlar.AnyAsync(h => h.Id == hayvanId);

        var id = KullaniciId(kullanici);
        if (id == null)
            return false;

        if (await _db.Hayvanlar.AnyAsync(h => h.Id == hayvanId && h.SahipId == id))
            return true;

        // Veteriner yalnızca kendi randevusu olan hayvanın kaydını görür.
        if (!kullanici.IsInRole(Roller.Veteriner))
            return false;

        var hekimId = await _db.Hekimler
            .Where(h => h.KullaniciId == id)
            .Select(h => (int?)h.Id)
            .FirstOrDefaultAsync();
        if (hekimId == null)
            return false;

        return await _db.Randevular.AnyAsync(r => r.HayvanId == hayvanId && r.HekimId == hekimId);
    }

    public async Task<bool> RandevuyuGorebilir(ClaimsPrincipal kullanici, int randevuId)
    {
        var randevu = await _db.Randevular.AsNoTracking()
            .Include(r => r.Hayvan)
            .Include(r => r.Hekim)
            .FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu == null)
            return false;

        if (kullanici.IsInRole(Roller.Admin))
            return true;

        var id = KullaniciId(kullanici);
        if (id == null)
            return false;

        if (randevu.Hayvan?.SahipId == id)
            return true;

        return kullanici.IsInRole(Roller.Veteriner) && randevu.Hekim?.KullaniciId == id;
    }

    // Onay, red ve muayene notu: yalnızca o randevunun hekimi veya admin.
    public async Task<bool> RandevuyuYonetebilir(ClaimsPrincipal kullanici, int randevuId)
    {
        if (kullanici.IsInRole(Roller.Admin))
            return await _db.Randevular.AnyAsync(r => r.Id == randevuId);

        var id = KullaniciId(kullanici);
        if (id == null || !kullanici.IsInRole(Roller.Veteriner))
            return false;

        return await _db.Randevular.AnyAsync(r => r.Id == randevuId && r.Hekim!.KullaniciId == id);
    }
}
