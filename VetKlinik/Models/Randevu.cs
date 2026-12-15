using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models.Enums;

namespace VetKlinik.Models;

// Hayvan sahibinin aldığı randevu.
public class Randevu
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }

    [Display(Name = "Tarih / Saat")]
    public DateTime BaslangicZamani { get; set; }

    // Süre ve ücret randevu anında hizmetten KOPYALANIR.
    // Böylece hizmetin fiyatı sonradan değişse bile eski randevunun bilgisi bozulmaz.
    [Display(Name = "Süre (dk)")]
    public int SureDakika { get; set; }

    [Precision(10, 2)]
    [Display(Name = "Ücret (₺)")]
    public decimal Ucret { get; set; }

    // Yeni randevu her zaman "Bekliyor" durumunda oluşur.
    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    // Randevu tamamlandığında veterinerin girdiği muayene notu.
    [StringLength(2000)]
    [Display(Name = "Muayene Notu")]
    public string? MuayeneNotu { get; set; }

    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

    // Hesaplanan alan: çakışma kontrolünde kullanılır, veritabanına yazılmaz.
    [NotMapped]
    public DateTime BitisZamani => BaslangicZamani.AddMinutes(SureDakika);

    // Hesaplanan alan: veteriner bu randevuya muayene notu yazabilir mi?
    // Randevu onaylanmış (veya tamamlanmış, not düzeltilecek) olmalı ve randevu günü gelmiş olmalı.
    // Sayfalar "Muayene Notu" butonunu göstermek için kullanır; asıl kontrol RandevuServisi'nde.
    [NotMapped]
    public bool MuayeneNotuYazilabilir =>
        (Durum == RandevuDurumu.Onaylandi || Durum == RandevuDurumu.Tamamlandi)
        && BaslangicZamani.Date <= DateTime.Today;
}
