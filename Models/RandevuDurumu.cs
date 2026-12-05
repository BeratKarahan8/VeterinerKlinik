namespace VeterinerKlinik.Models;

// Randevu önce bekler; hekim onaylar, reddeder ya da muayene bitince tamamlar.
public enum RandevuDurumu
{
    Bekliyor,
    Onaylandi,
    Reddedildi,
    Tamamlandi
}
