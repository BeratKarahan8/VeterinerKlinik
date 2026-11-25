using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.ViewModels;

// Giriş formunun alabileceği alanlar
public class GirisVM
{
    [Required(ErrorMessage = "{0} zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta yazın.")]
    [Display(Name = "E-posta")]
    public string? Eposta { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [DataType(DataType.Password)]
    [Display(Name = "Parola")]
    public string? Parola { get; set; }

    [Display(Name = "Beni hatırla")]
    public bool BeniHatirla { get; set; }
}
