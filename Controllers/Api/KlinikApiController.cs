using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Models.Dtos;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers.Api;

// Sayfaların kullandığı servisin HTTP hali. Cevap entity değil DTO'dur.
[ApiController]
[Authorize]
[IgnoreAntiforgeryToken]
public class KlinikApiController : ControllerBase
{
    private readonly UygulamaDbContext _db;
    private readonly RandevuServisi _servis;
    private readonly ErisimServisi _erisim;

    public KlinikApiController(UygulamaDbContext db, RandevuServisi servis, ErisimServisi erisim)
    {
        _db = db;
        _servis = servis;
        _erisim = erisim;
    }

    // GET /api/hekimler
    [HttpGet("/api/hekimler")]
    public async Task<ActionResult<List<HekimDto>>> Hekimler()
    {
        var hekimler = await _db.Hekimler
            .AsNoTracking()
            .Include(h => h.Klinik)
            .Include(h => h.Hizmetler)
            .OrderBy(h => h.AdSoyad)
            .ToListAsync();

        // Liste bellekte DTO'ya çevrilir; dışarıya KullaniciId gitmez.
        var dto = hekimler.Select(h => new HekimDto
        {
            Id = h.Id,
            AdSoyad = h.AdSoyad,
            Uzmanlik = h.Uzmanlik,
            KlinikAdi = h.Klinik?.Ad ?? "",
            HizmetAdlari = h.Hizmetler.Select(x => x.Ad).OrderBy(a => a).ToList()
        }).ToList();

        return Ok(dto);
    }

    // GET /api/uygun-saatler?hizmetId=1&tarih=2026-12-15
    [HttpGet("/api/uygun-saatler")]
    public async Task<ActionResult<List<UygunSaatDto>>> UygunSaatler(int hizmetId, string? tarih)
    {
        if (hizmetId <= 0 || !DateOnly.TryParse(tarih, out var gun))
            return BadRequest(new { mesaj = "hizmetId ve tarih (yyyy-MM-dd) zorunludur." });

        if (!await _db.Hizmetler.AnyAsync(h => h.Id == hizmetId))
            return NotFound(new { mesaj = "Hizmet bulunamadı." });

        var liste = await _servis.UygunSaatleriGetir(hizmetId, gun);
        return Ok(liste);
    }

    // GET /api/hayvanlar/5/asilar
    [HttpGet("/api/hayvanlar/{hayvanId:int}/asilar")]
    public async Task<ActionResult<List<AsiDto>>> Asilar(int hayvanId)
    {
        if (!await _db.Hayvanlar.AnyAsync(h => h.Id == hayvanId))
            return NotFound(new { mesaj = "Hayvan bulunamadı." });
        if (!await _erisim.HayvaniGorebilir(User, hayvanId))
            return NotFound(new { mesaj = "Hayvan bulunamadı." });

        return Ok(await _servis.AsiListesi(hayvanId));
    }

    // POST /api/hayvanlar/5/asilar
    [HttpPost("/api/hayvanlar/{hayvanId:int}/asilar")]
    public async Task<ActionResult<AsiDto>> AsiEkle(int hayvanId, AsiOlusturDto girdi)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);
        if (!await _erisim.HayvaniGorebilir(User, hayvanId))
            return NotFound(new { mesaj = "Hayvan bulunamadı." });
        if (girdi.SonrakiDozTarihi != null && girdi.SonrakiDozTarihi < girdi.YapildigiTarih)
            return BadRequest(new { mesaj = "Sonraki doz, aşının yapıldığı günden önce olamaz." });

        var kayit = new AsiKaydi
        {
            HayvanId = hayvanId,
            AsiAdi = girdi.AsiAdi!.Trim(),
            YapildigiTarih = girdi.YapildigiTarih!.Value,
            SonrakiDozTarihi = girdi.SonrakiDozTarihi
        };
        _db.AsiKayitlari.Add(kayit);
        await _db.SaveChangesAsync();

        var dto = (await _servis.AsiListesi(hayvanId)).First(a => a.Id == kayit.Id);
        return Created($"/api/hayvanlar/{hayvanId}/asilar", dto);
    }

    // GET /api/rapor/hizmetler  — LINQ gruplama
    [Authorize(Roles = Roller.Admin)]
    [HttpGet("/api/rapor/hizmetler")]
    public async Task<ActionResult<List<HizmetRaporDto>>> Rapor()
    {
        return Ok(await _servis.HizmetRaporu());
    }
}
