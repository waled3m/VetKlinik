using System.ComponentModel.DataAnnotations;
using VetKlinik.Models.Enums;

namespace VetKlinik.Models.Dtos;

// DTO (Data Transfer Object): REST API'nin dışarıya verdiği ve dışarıdan aldığı veriler.
// Model (entity) sınıflarını doğrudan döndürmüyoruz, çünkü:
//  1) Gizli alanlar dışarı çıkmasın (ör. hayvanın SahipId'si, veterinerin KullaniciId'si).
//  2) İlişkiler JSON'a çevrilirken sonsuz döngü olmasın (Randevu -> Veteriner -> Randevular -> Veteriner ...).
//  3) API'nin şekli veritabanı tablolarından bağımsız kalsın; tablo değişse de API aynı kalabilir.
// record: sadece veri taşıyan, tek satırda yazılabilen sınıf.

public record HizmetDto(int Id, string Ad, string? Aciklama, int SureDakika, decimal Ucret);

public record VeterinerDto(int Id, string AdSoyad, List<string> UzmanlikAlanlari, List<string> Hizmetler);

// Bir veteriner ve seçilen günde boş olan başlangıç saatleri ("09:00", "09:15" ...).
public record UygunVeterinerDto(int VeterinerId, string AdSoyad, List<string> BosSaatler);

public record HayvanDto(int Id, string Ad, string Tur, string? Irk);

public record AsiDto(string AsiAdi, DateOnly UygulamaTarihi, DateOnly? SonrakiDozTarihi, string? Not);

// Yaklaşan doz: hangi aşı, hangi gün ve o güne kaç gün kaldı.
public record YaklasanAsiDto(string AsiAdi, DateOnly Tarih, int KalanGun);

// Bir hayvanın aşı takvimi: geçmiş aşıları ve yaklaşan dozları.
public record AsiTakvimiDto(int HayvanId, string HayvanAdi, List<AsiDto> GecmisAsilar, List<YaklasanAsiDto> YaklasanAsilar);

public record RandevuDto(int Id, string HayvanAdi, string VeterinerAdi, string HizmetAdi,
                         DateTime BaslangicZamani, int SureDakika, decimal Ucret, string Durum)
{
    // Randevu (entity) -> RandevuDto dönüşümü tek yerde: REST API ve MCP aracı bu metodu kullanır.
    // Randevu, hayvan/veteriner/hizmet ilişkileriyle okunmuş olmalı (IRandevuServisi.GetirAsync gibi).
    public static RandevuDto Randevudan(Randevu r) => new(
        r.Id,
        r.EvcilHayvan?.Ad ?? "",
        r.Veteriner?.AdSoyad ?? "",
        r.Hizmet?.Ad ?? "",
        r.BaslangicZamani,
        r.SureDakika,
        r.Ucret,
        r.Durum.GorunenAd());
}

// Hizmet türüne göre rapor satırı: kaç randevu var, kaçı tamamlandı, tamamlananlardan ne kadar ciro yapıldı.
public record HizmetRaporDto(int HizmetId, string HizmetAdi, int RandevuSayisi, int TamamlananSayisi, decimal Ciro);

// POST /api/randevular isteğinin gövdesi (JSON).
// [ApiController] bu kuralları kendisi kontrol eder; uymayan istek action'a hiç gelmeden 400 Bad Request alır.
public class RandevuOlusturDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Hayvan seçilmelidir (evcilHayvanId).")]
    public int EvcilHayvanId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Veteriner seçilmelidir (veterinerId).")]
    public int VeterinerId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Hizmet seçilmelidir (hizmetId).")]
    public int HizmetId { get; set; }

    [Required(ErrorMessage = "Randevu zamanı zorunludur (baslangicZamani).")]
    public DateTime? BaslangicZamani { get; set; }
}
