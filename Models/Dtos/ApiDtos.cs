using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models.Dtos;

// API, entity değil bu sade sınıfları döndürür. İçlerinde şifre veya kullanıcı Id'si yok.

public class HekimDto
{
    public int Id { get; set; }
    public string AdSoyad { get; set; } = "";
    public string Uzmanlik { get; set; } = "";
    public string KlinikAdi { get; set; } = "";
    public List<string> HizmetAdlari { get; set; } = new();
}

public class UygunSaatDto
{
    public int HekimId { get; set; }
    public string HekimAdi { get; set; } = "";
    public string Uzmanlik { get; set; } = "";
    public DateTime Baslangic { get; set; }
    public string Saat { get; set; } = "";
}

public class AsiDto
{
    public int Id { get; set; }
    public string AsiAdi { get; set; } = "";
    public DateOnly YapildigiTarih { get; set; }
    public DateOnly? SonrakiDozTarihi { get; set; }
    public bool Yaklasiyor { get; set; }
}

public class HizmetRaporDto
{
    public int HizmetId { get; set; }
    public string HizmetAdi { get; set; } = "";
    public int RandevuSayisi { get; set; }
    public decimal Ciro { get; set; }
}

public class AsiOlusturDto
{
    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(80)]
    public string? AsiAdi { get; set; }

    [Required(ErrorMessage = "Yapıldığı tarih zorunludur.")]
    public DateOnly? YapildigiTarih { get; set; }

    public DateOnly? SonrakiDozTarihi { get; set; }
}
