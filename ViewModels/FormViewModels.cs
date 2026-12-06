using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinik.Models;
using VeterinerKlinik.Validation;

namespace VeterinerKlinik.ViewModels;

public class SilOnayVM
{
    public int Id { get; set; }
    public string Baslik { get; set; } = "";
    public string Aciklama { get; set; } = "";
    public string Controller { get; set; } = "";
    public string Action { get; set; } = "Sil";
    public string DonusAdresi { get; set; } = "/";
}

public class AnaSayfaVM
{
    public List<Hizmet> Hizmetler { get; set; } = new();
    public List<Hekim> Hekimler { get; set; } = new();
    public string? SonHayvan { get; set; }
}

public class KlinikFormVM : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "{0} {2}-{1} karakter olmalıdır.")]
    [BuyukHarfleBaslar]
    [Display(Name = "Klinik adı")]
    public string? Ad { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(200)]
    [Display(Name = "Adres")]
    public string? Adres { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(20)]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    [Display(Name = "Açılış")]
    public TimeOnly Acilis { get; set; } = new(9, 0);

    [Display(Name = "Kapanış")]
    public TimeOnly Kapanis { get; set; } = new(18, 0);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Kapanis <= Acilis)
            yield return new ValidationResult("Kapanış saati açılıştan sonra olmalıdır.", new[] { nameof(Kapanis) });
    }
}

public class HizmetFormVM
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik seçin.")]
    [Display(Name = "Klinik")]
    public int? KlinikId { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(80, MinimumLength = 2)]
    [BuyukHarfleBaslar]
    [Display(Name = "Hizmet adı")]
    public string? Ad { get; set; }

    [StringLength(300)]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [Range(10, 240, ErrorMessage = "{0} 10 ile 240 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (dakika)")]
    public int? SureDakika { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [Range(0, 100000, ErrorMessage = "{0} 0 ile 100000 arasında olmalıdır.")]
    [Display(Name = "Ücret")]
    public decimal? Ucret { get; set; }

    public List<SelectListItem> Klinikler { get; set; } = new();
}

public class HekimFormVM : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik seçin.")]
    [Display(Name = "Klinik")]
    public int? KlinikId { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(80, MinimumLength = 3)]
    [BuyukHarfleBaslar]
    [Display(Name = "Ad soyad")]
    public string? AdSoyad { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(80)]
    [Display(Name = "Uzmanlık")]
    public string? Uzmanlik { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta yazın.")]
    [Display(Name = "E-posta")]
    public string? Eposta { get; set; }

    // Düzenlemede boş bırakılırsa parola değişmez. Zorunluluk sunucuda, yeni kayıtta kontrol edilir.
    [StringLength(100, MinimumLength = 3, ErrorMessage = "{0} en az {2} karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Parola")]
    public string? Parola { get; set; }

    [Display(Name = "Verebildiği hizmetler")]
    public List<int> HizmetIdleri { get; set; } = new();

    public List<SelectListItem> Klinikler { get; set; } = new();
    public List<SelectListItem> HizmetSecenekleri { get; set; } = new();
    public bool YeniKayit { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (HizmetIdleri == null || HizmetIdleri.Count == 0)
            yield return new ValidationResult("En az bir hizmet seçin.", new[] { nameof(HizmetIdleri) });
    }
}

public class MusaitlikFormVM : IValidatableObject
{
    public int HekimId { get; set; }

    [Range(0, 6, ErrorMessage = "Gün seçin.")]
    [Display(Name = "Gün")]
    public int HaftaninGunu { get; set; } = 1;

    [Display(Name = "Başlangıç")]
    public TimeOnly Baslangic { get; set; } = new(9, 0);

    [Display(Name = "Bitiş")]
    public TimeOnly Bitis { get; set; } = new(17, 0);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Bitis <= Baslangic)
            yield return new ValidationResult("Bitiş saati başlangıçtan sonra olmalıdır.", new[] { nameof(Bitis) });
    }
}

public class HayvanFormVM
{
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(40, MinimumLength = 2)]
    [BuyukHarfleBaslar]
    [Display(Name = "Ad")]
    public string? Ad { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(40)]
    [Display(Name = "Tür")]
    public string? Tur { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(40)]
    [Display(Name = "Irk")]
    public string? Irk { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [Display(Name = "Doğum tarihi")]
    public DateOnly? DogumTarihi { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    // Alt sınır noktalı yazıldı. Site Türkçe olduğu için bu sayıyı kültürden bağımsız okusun.
    [Range(typeof(decimal), "0.1", "200", ParseLimitsInInvariantCulture = true, ErrorMessage = "Kilo 0,1 ile 200 arasında olmalıdır.")]
    [Display(Name = "Kilo")]
    public decimal? Kilo { get; set; }

    [Display(Name = "Fotoğraf")]
    public IFormFile? Fotograf { get; set; }

    public string? MevcutFotograf { get; set; }
}

public class AsiFormVM : IValidatableObject
{
    public int Id { get; set; }
    public int HayvanId { get; set; }
    public string HayvanAdi { get; set; } = "";

    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(80, MinimumLength = 2)]
    [Display(Name = "Aşı adı")]
    public string? AsiAdi { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [Display(Name = "Yapıldığı tarih")]
    public DateOnly? YapildigiTarih { get; set; }

    [Display(Name = "Sonraki doz")]
    public DateOnly? SonrakiDozTarihi { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (SonrakiDozTarihi != null && YapildigiTarih != null && SonrakiDozTarihi < YapildigiTarih)
            yield return new ValidationResult("Sonraki doz, aşının yapıldığı günden önce olamaz.", new[] { nameof(SonrakiDozTarihi) });
    }
}

public class RandevuFormVM
{
    [Required(ErrorMessage = "Hayvan seçin.")]
    [Display(Name = "Evcil hayvan")]
    public int? HayvanId { get; set; }

    [Required(ErrorMessage = "Hizmet seçin.")]
    [Display(Name = "Hizmet")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "Tarih seçin.")]
    [Display(Name = "Tarih")]
    public DateOnly? Tarih { get; set; }

    [Required(ErrorMessage = "Listeden bir saat seçin.")]
    public int? HekimId { get; set; }

    [Required(ErrorMessage = "Listeden bir saat seçin.")]
    public DateTime? Baslangic { get; set; }

    public List<SelectListItem> Hayvanlar { get; set; } = new();
    public List<SelectListItem> Hizmetler { get; set; } = new();
}

public class ReddetVM
{
    public int Id { get; set; }
    public string Ozet { get; set; } = "";

    [Required(ErrorMessage = "Red nedeni yazın.")]
    [StringLength(300)]
    [Display(Name = "Red nedeni")]
    public string? Neden { get; set; }
}

public class TamamlaVM
{
    public int Id { get; set; }
    public string Ozet { get; set; } = "";

    [Required(ErrorMessage = "Muayene notu zorunludur.")]
    [StringLength(1000, MinimumLength = 5, ErrorMessage = "Not en az 5 karakter olmalıdır.")]
    [Display(Name = "Muayene notu")]
    public string? Not { get; set; }
}
