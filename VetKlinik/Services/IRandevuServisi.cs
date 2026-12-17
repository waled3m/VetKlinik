using VetKlinik.Models;
using VetKlinik.Models.Dtos;
using VetKlinik.Models.Enums;

namespace VetKlinik.Services;

// Randevu almak için gereken bilgiler (kim aldığı ayrıca sahipId olarak verilir).
public record RandevuTalebi(int EvcilHayvanId, int VeterinerId, int HizmetId, DateTime BaslangicZamani);

// Randevu iş kuralları tek bir yerde: bu servis.
// Controller sadece formu alır ve servisi çağırır. İleride REST API ve MCP sunucusu da
// AYNI servisi kullanacak; böylece kurallar (çakışma, çalışma saati ...) üç kere yazılmaz.
public interface IRandevuServisi
{
    // ---------- Hayvan sahibi (Uye) işlemleri ----------

    // Kuralları kontrol eder, uygunsa "Bekliyor" durumunda yeni randevu oluşturur.
    Task<IslemSonucu<Randevu>> OlusturAsync(string sahipId, RandevuTalebi talep);

    // Hayvan sahibinin bütün randevuları (yeniden eskiye).
    Task<List<Randevu>> SahibinRandevulariAsync(string sahipId);

    // Hayvan sahibi kendi randevusunu iptal eder.
    Task<IslemSonucu> IptalEtAsync(int randevuId, string sahipId);

    // Seçilen hizmet için, verilen günde boş saati olan veterinerler ve boş başlangıç saatleri.
    // REST API (GET /api/hizmetler/{id}/uygun-saatler) ve MCP aracı (uygun_saatler) bu metodu kullanır.
    // Hizmet yoksa veya tarih geçmişteyse hata döner.
    Task<IslemSonucu<List<UygunVeterinerDto>>> UygunSaatlerAsync(int hizmetId, DateOnly tarih);

    // ---------- Klinik tarafı (Admin / Veteriner) işlemleri ----------
    // veterinerId parametresi "kimin adına" sorusunun cevabıdır:
    //   bir veterinerin Id'si -> sadece o veterinerin randevuları (veteriner kendi randevularını yönetir)
    //   null                  -> bütün randevular (admin)

    // Randevu listesi; durum verilirse sadece o durumdakiler.
    Task<List<Randevu>> ListeleAsync(int? veterinerId, RandevuDurumu? durum);

    // Her durumda kaç randevu var? (Durum sekmelerindeki ve admin panelindeki sayılar.)
    Task<Dictionary<RandevuDurumu, int>> DurumSayilariAsync(int? veterinerId);

    // Tek randevu; hayvan, sahibi, veteriner ve hizmet bilgileriyle. Bulunamazsa null.
    Task<Randevu?> GetirAsync(int randevuId);

    // Bekleyen randevuyu onaylar veya reddeder.
    Task<IslemSonucu> OnaylaAsync(int randevuId, int? veterinerId);
    Task<IslemSonucu> ReddetAsync(int randevuId, int? veterinerId);

    // Veteriner muayene notunu yazar: onaylı randevu "Tamamlandı" olur.
    // Randevu zaten tamamlanmışsa sadece not güncellenir (yazım hatası düzeltme).
    Task<IslemSonucu> MuayeneNotuKaydetAsync(int randevuId, int veterinerId, string? muayeneNotu);

    // Hayvanın tamamlanmış muayeneleri (muayene geçmişi), yeniden eskiye.
    // Hayvanın kime ait olduğu kontrolü çağıran tarafta yapılır.
    Task<List<Randevu>> MuayeneGecmisiAsync(int evcilHayvanId);

    // Randevuyu veritabanından tamamen siler (sadece admin kullanır).
    Task<IslemSonucu> SilAsync(int randevuId);
}
