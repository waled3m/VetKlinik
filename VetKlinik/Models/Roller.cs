namespace VetKlinik.Models;

// Sistemdeki rol adları. Her yerde aynı yazımı kullanmak için sabit (const) olarak tutuyoruz;
// böylece [Authorize(Roles = Roller.Admin)] gibi kullanımlarda yazım hatası olmaz.
public static class Roller
{
    public const string Admin = "Admin";         // Her şeyi yönetir (hizmet, veteriner, randevu onayı)
    public const string Veteriner = "Veteriner"; // Kendi randevularını görür, onaylar/reddeder, muayene notu girer
    public const string Uye = "Uye";             // Hayvan sahibi: hayvan ekler, randevu alır

    public static readonly string[] Hepsi = { Admin, Veteriner, Uye };
}
