using System.ComponentModel.DataAnnotations;
using VeterinerKlinik.Validation;

namespace VeterinerKlinik.ViewModels;

// Üye olma formunun alanları.
// Rol bilgisi burada YOK, kayıt olan herkesi sunucuda "Uye" yapıyoruz (over-posting olmasın diye).
public class KayitVM
{
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(60, MinimumLength = 3, ErrorMessage = "{0} {2}-{1} karakter olmalıdır.")]
    [BuyukHarfleBaslar]
    [Display(Name = "Ad Soyad")]
    public string? AdSoyad { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta yazın.")]
    [Display(Name = "E-posta")]
    public string? Eposta { get; set; }

    // Zorunlu değil ama yazılırsa 05xx ile başlayan 11 haneli olmalı
    [RegularExpression(@"^05\d{9}$", ErrorMessage = "Telefon 05XXXXXXXXX biçiminde olmalıdır.")]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "{0} en az {2} karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Parola")]
    public string? Parola { get; set; }

    [Compare(nameof(Parola), ErrorMessage = "Parolalar aynı değil.")]
    [DataType(DataType.Password)]
    [Display(Name = "Parola (tekrar)")]
    public string? ParolaTekrar { get; set; }
}
