namespace VetKlinik.Services;

// Servis metotlarının ortak dönüş tipi: işlem başarılı mı, değilse neden?
// Controller (web sayfası), ileride REST API ve MCP aracı aynı servisi kullanacak;
// her biri bu sonuca bakıp kendi biçiminde cevap verir (sayfada mesaj, API'de 400 Bad Request vb.).
public class IslemSonucu
{
    public bool Basarili { get; protected init; }
    public string? Hata { get; protected init; }

    public static IslemSonucu Tamam() => new() { Basarili = true };
    public static IslemSonucu Hatali(string hata) => new() { Basarili = false, Hata = hata };
}

// Başarılı olunca bir veri de döndüren sürüm (ör. oluşturulan randevu).
public class IslemSonucu<T> : IslemSonucu
{
    public T? Veri { get; private init; }

    public static IslemSonucu<T> Tamam(T veri) => new() { Basarili = true, Veri = veri };
    public static new IslemSonucu<T> Hatali(string hata) => new() { Basarili = false, Hata = hata };
}
