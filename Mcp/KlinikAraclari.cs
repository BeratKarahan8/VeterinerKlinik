using System.ComponentModel;
using System.Security.Claims;
using System.Text;
using ModelContextProtocol.Server;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Mcp;

// Yapay zeka asistanının çağırdığı üç araç. İş kuralı RandevuServisi'nde, burada değil.
[McpServerToolType]
public static class KlinikAraclari
{
    [McpServerTool(Name = "uygun_saatler")]
    [Description("Secilen hizmet ve tarih icin bos hekim ve saatleri listeler. tarih yyyy-MM-dd bicimindedir.")]
    public static async Task<string> UygunSaatler(
        int hizmetId,
        string tarih,
        RandevuServisi servis,
        IHttpContextAccessor erisim)
    {
        var yasak = OturumYok(erisim);
        if (yasak != null)
            return yasak;

        if (!DateOnly.TryParse(tarih, out var gun))
            return "Tarih yyyy-MM-dd biciminde olmali. Ornek: 2026-12-15";

        var saatler = await servis.UygunSaatleriGetir(hizmetId, gun);
        if (saatler.Count == 0)
            return $"{gun:dd.MM.yyyy} tarihinde bu hizmet icin bos saat yok.";

        var metin = new StringBuilder();
        metin.AppendLine($"{gun:dd.MM.yyyy} icin bos saatler:");
        foreach (var s in saatler)
            metin.AppendLine($"- {s.HekimAdi} ({s.Uzmanlik}) hekimId={s.HekimId} saat={s.Saat} baslangic={s.Baslangic:yyyy-MM-ddTHH:mm}");
        return metin.ToString();
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Giris yapan kullanicinin evcil hayvaninin gecmis ve yaklasan asilarini dondurur. Baska kullanicinin hayvanini vermez.")]
    public static async Task<string> AsiTakvimi(
        string hayvanAdi,
        RandevuServisi servis,
        IHttpContextAccessor erisim)
    {
        var (id, yonetici, hata) = Kim(erisim);
        if (hata != null)
            return hata;

        var hayvanlar = await servis.HayvanAdlaBul(id!, yonetici, hayvanAdi);
        if (hayvanlar.Count == 0)
            return $"\"{hayvanAdi}\" adinda, size ait bir hayvan bulunamadi.";
        if (hayvanlar.Count > 1)
            return "Bu adda birden fazla hayvan var. Daha acik bir ad kullanin.";

        var hayvan = hayvanlar[0];
        var asilar = await servis.AsiListesi(hayvan.Id);
        if (asilar.Count == 0)
            return $"{hayvan.Ad} icin kayitli asi yok.";

        var metin = new StringBuilder();
        metin.AppendLine($"{hayvan.Ad} ({hayvan.Tur}, {hayvan.Irk}) asi takvimi:");
        foreach (var a in asilar)
        {
            var sonraki = a.SonrakiDozTarihi?.ToString("dd.MM.yyyy") ?? "planlanmadi";
            var yaklasan = a.Yaklasiyor ? " [30 gun icinde]" : "";
            metin.AppendLine($"- {a.AsiAdi}: yapildi {a.YapildigiTarih:dd.MM.yyyy}, sonraki doz {sonraki}{yaklasan}");
        }
        return metin.ToString();
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Bekliyor durumunda randevu olusturur. Cakisma varsa nedenini aciklar, kayit acmaz. tarihSaat yyyy-MM-ddTHH:mm bicimindedir.")]
    public static async Task<string> RandevuOlustur(
        string hayvanAdi,
        int hizmetId,
        int hekimId,
        string tarihSaat,
        RandevuServisi servis,
        IHttpContextAccessor erisim)
    {
        var (id, yonetici, hata) = Kim(erisim);
        if (hata != null)
            return hata;

        if (!DateTime.TryParse(tarihSaat, out var baslangic))
            return "tarihSaat yyyy-MM-ddTHH:mm biciminde olmali. Ornek: 2026-12-15T10:00";

        var hayvanlar = await servis.HayvanAdlaBul(id!, yonetici, hayvanAdi);
        if (hayvanlar.Count == 0)
            return $"\"{hayvanAdi}\" adinda, size ait bir hayvan bulunamadi. Randevu olusturulmadi.";
        if (hayvanlar.Count > 1)
            return "Bu adda birden fazla hayvan var. Randevu olusturulmadi.";

        var sonuc = await servis.Olustur(id!, yonetici, hayvanlar[0].Id, hizmetId, hekimId, baslangic);
        return sonuc.Mesaj;
    }

    // Oturum yoksa aracı çalıştırmıyoruz. Uç zaten [Authorize] ama araç da kendi kontrolünü yapar.
    private static string? OturumYok(IHttpContextAccessor erisim)
    {
        var kullanici = erisim.HttpContext?.User;
        if (kullanici?.Identity?.IsAuthenticated == true)
            return null;
        return "Bu arac yalnizca giris yapmis kullanici icin calisir.";
    }

    private static (string? id, bool yonetici, string? hata) Kim(IHttpContextAccessor erisim)
    {
        var yok = OturumYok(erisim);
        if (yok != null)
            return (null, false, yok);

        var kullanici = erisim.HttpContext!.User;
        var id = kullanici.FindFirstValue(ClaimTypes.NameIdentifier);
        var yonetici = kullanici.IsInRole(Roller.Admin);
        return (id, yonetici, null);
    }
}
