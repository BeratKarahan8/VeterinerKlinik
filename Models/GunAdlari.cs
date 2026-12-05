namespace VeterinerKlinik.Models;

// Haftanın gününü ekranda Türkçe göstermek için. Indeks, DayOfWeek sayısıyla aynıdır.
public static class GunAdlari
{
    public static readonly string[] Hepsi =
    {
        "Pazar", "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma", "Cumartesi"
    };

    public static string Yaz(int gun) => gun >= 0 && gun < Hepsi.Length ? Hepsi[gun] : "?";
}
