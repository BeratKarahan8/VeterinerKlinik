namespace VeterinerKlinik.Models;

// Hekimin haftanın hangi günü, hangi saatler arasında randevu kabul ettiği.
public class Musaitlik
{
    public int Id { get; set; }
    public int HekimId { get; set; }
    public Hekim? Hekim { get; set; }

    // .NET DayOfWeek ile aynı: 0 pazar, 1 pazartesi, ... 6 cumartesi.
    public int HaftaninGunu { get; set; }
    public TimeOnly Baslangic { get; set; }
    public TimeOnly Bitis { get; set; }
}
