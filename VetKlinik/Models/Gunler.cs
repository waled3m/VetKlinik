namespace VetKlinik.Models;

// DayOfWeek, .NET'in hazır enum'udur ve değerleri İngilizcedir (Monday, Tuesday ...).
// Ayrıca haftayı Pazar (Sunday = 0) ile başlatır. Bu küçük yardımcı sınıf
// günleri Türkçe göstermek ve haftayı Türkiye'deki gibi Pazartesi'den başlatmak için var.
public static class Gunler
{
    // Ekranda ve sıralamada kullanılan gün sırası: Pazartesi ... Pazar
    public static readonly DayOfWeek[] HaftaSirasi =
    {
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
    };

    public static string TurkceAd(DayOfWeek gun) => gun switch
    {
        DayOfWeek.Monday => "Pazartesi",
        DayOfWeek.Tuesday => "Salı",
        DayOfWeek.Wednesday => "Çarşamba",
        DayOfWeek.Thursday => "Perşembe",
        DayOfWeek.Friday => "Cuma",
        DayOfWeek.Saturday => "Cumartesi",
        DayOfWeek.Sunday => "Pazar",
        _ => gun.ToString()
    };

    // Sıralama için günün haftadaki yeri: Pazartesi = 0, Salı = 1 ... Pazar = 6
    public static int Sira(DayOfWeek gun) => Array.IndexOf(HaftaSirasi, gun);
}
