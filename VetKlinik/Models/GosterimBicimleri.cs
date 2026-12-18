using System.Globalization;
using VetKlinik.Models.Enums;

namespace VetKlinik.Models;

// Ekranda para ve kilo göstermek için Türkçe sayı biçimi: 1.500,50 (binlik ayırıcı nokta, ondalık ayırıcı virgül).
// Uygulamanın kültüründe ondalık ayırıcı bilerek nokta yapıldı (Program.cs): tarayıcının sayı kutusu
// ücreti her zaman "1500.50" diye gönderir. O ayar formdan gelen sayıyı doğru okumak içindir;
// kullanıcıya GÖSTERİRKEN ise bu metotlarla gerçek Türkçe biçimi kullanıyoruz.
// Kullanım (view'larda): @hizmet.Ucret.TL()  ->  "1.500,00 ₺"     @hayvan.Kilo.Sayi()  ->  "4,50"
public static class GosterimBicimleri
{
    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    public static string TL(this decimal tutar) => tutar.ToString("N2", Turkce) + " ₺";

    public static string Sayi(this decimal deger) => deger.ToString("N2", Turkce);

    // Doğum tarihinden yaş: 1 yaşından küçükse ay olarak ("5 aylık"), büyükse yıl olarak ("3 yaşında").
    public static string Yas(this DateOnly dogumTarihi)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var ay = (bugun.Year - dogumTarihi.Year) * 12 + bugun.Month - dogumTarihi.Month;
        if (bugun.Day < dogumTarihi.Day)
        {
            ay--; // bu ayki doğum günü henüz gelmedi
        }

        if (ay < 1)
        {
            return "1 aylıktan küçük";
        }
        return ay < 12 ? $"{ay} aylık" : $"{ay / 12} yaşında";
    }

    // Fotoğrafı olmayan hayvan için türüne göre simge.
    public static string Simge(this HayvanTuru tur) => tur switch
    {
        HayvanTuru.Kedi => "🐱",
        HayvanTuru.Kopek => "🐶",
        HayvanTuru.Kus => "🐦",
        HayvanTuru.Tavsan => "🐰",
        HayvanTuru.Hamster => "🐹",
        HayvanTuru.Surungen => "🦎",
        _ => "🐾"
    };
}
