namespace VetKlinik.Services;

// IFotografServisi'nin gerçek hali: fotoğraflar wwwroot/uploads/hayvanlar klasörüne dosya olarak kaydedilir,
// veritabanında sadece adresi (EvcilHayvan.FotografYolu) tutulur.
// Program.cs'te "/uploads" adresi bu klasöre bağlanır; tarayıcı fotoğrafı bu adresten açar.
public class FotografServisi : IFotografServisi
{
    // Sayfalarda kullanılan adresin başı ve diskteki klasör (wwwroot'a göre).
    private const string AdresKlasoru = "/uploads/hayvanlar/";
    private const long EnBuyukBoyut = 2 * 1024 * 1024; // 2 MB
    private static readonly string[] IzinVerilenUzantilar = { ".jpg", ".jpeg", ".png", ".webp" };

    private readonly string _klasorYolu;

    // IWebHostEnvironment: uygulamanın çalıştığı ortam; WebRootPath = projedeki wwwroot klasörünün tam yolu.
    public FotografServisi(IWebHostEnvironment ortam)
    {
        _klasorYolu = Path.Combine(ortam.WebRootPath, "uploads", "hayvanlar");
    }

    public string? KontrolEt(IFormFile dosya)
    {
        var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
        if (!IzinVerilenUzantilar.Contains(uzanti))
        {
            return "Fotoğraf JPG, PNG veya WEBP biçiminde olmalıdır.";
        }

        if (dosya.Length == 0)
        {
            return "Seçilen dosya boş.";
        }

        if (dosya.Length > EnBuyukBoyut)
        {
            return "Fotoğraf en fazla 2 MB olabilir.";
        }

        // Uzantı tek başına yetmez: bir metin dosyasının adı "kedi.png" yapılabilir.
        // Bu yüzden dosyanın ilk baytlarına ("imza") bakıp gerçekten resim olup olmadığını kontrol ediyoruz.
        if (!GercekResimMi(dosya))
        {
            return "Seçilen dosya geçerli bir resim değil.";
        }

        return null;
    }

    // Resim dosyalarının ilk baytları sabittir:
    //   JPG:  FF D8 FF
    //   PNG:  89 50 4E 47 ("‰PNG")
    //   WEBP: "RIFF" .... "WEBP"
    private static bool GercekResimMi(IFormFile dosya)
    {
        var bas = new byte[12];
        using var akis = dosya.OpenReadStream();
        var okunan = akis.ReadAtLeast(bas, bas.Length, throwOnEndOfStream: false);
        if (okunan < 3)
        {
            return false;
        }

        var jpg = bas[0] == 0xFF && bas[1] == 0xD8 && bas[2] == 0xFF;
        var png = okunan >= 4 && bas[0] == 0x89 && bas[1] == 0x50 && bas[2] == 0x4E && bas[3] == 0x47;
        var webp = okunan >= 12
                   && bas[0] == 'R' && bas[1] == 'I' && bas[2] == 'F' && bas[3] == 'F'
                   && bas[8] == 'W' && bas[9] == 'E' && bas[10] == 'B' && bas[11] == 'P';
        return jpg || png || webp;
    }

    public async Task<string> KaydetAsync(IFormFile dosya)
    {
        // Dosya adı olarak kullanıcının bilgisayarındaki ad değil, rastgele bir ad (Guid) kullanılır:
        // aynı adlı iki fotoğraf birbirinin üstüne yazılmaz ve dosya adına "../" gibi bir şey yazılarak
        // başka bir klasöre dosya kaydedilemez.
        var dosyaAdi = $"{Guid.NewGuid():N}{Path.GetExtension(dosya.FileName).ToLowerInvariant()}";

        Directory.CreateDirectory(_klasorYolu); // klasör yoksa oluşturur, varsa bir şey yapmaz

        // using: dosya yazıldıktan sonra kapatılır (açık kalırsa silinemez/okunamaz).
        await using var akis = new FileStream(Path.Combine(_klasorYolu, dosyaAdi), FileMode.CreateNew);
        await dosya.CopyToAsync(akis);

        return AdresKlasoru + dosyaAdi;
    }

    public void Sil(string? fotografYolu)
    {
        // Sadece bizim fotoğraf klasörümüzdeki dosyalar silinir.
        if (string.IsNullOrEmpty(fotografYolu) || !fotografYolu.StartsWith(AdresKlasoru))
        {
            return;
        }

        // GetFileName: adresten sadece dosya adını alır ("/uploads/hayvanlar/abc.jpg" -> "abc.jpg").
        var dosyaYolu = Path.Combine(_klasorYolu, Path.GetFileName(fotografYolu));
        if (File.Exists(dosyaYolu))
        {
            File.Delete(dosyaYolu);
        }
    }
}
