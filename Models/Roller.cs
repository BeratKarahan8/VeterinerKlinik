namespace VeterinerKlinik.Models;

// Rol adlarını tek bir yerde tutuyoruz ki her yerde "Admin" diye elle yazıp
// yazım hatası yapmayalım.
public static class Roller
{
    public const string Admin = "Admin";
    public const string Veteriner = "Veteriner";
    public const string Uye = "Uye";
}
