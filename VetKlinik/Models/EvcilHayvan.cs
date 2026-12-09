using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models.Enums;

namespace VetKlinik.Models;

// Hayvan sahibine (üyeye) ait evcil hayvan. Bir üyenin birden fazla hayvanı olabilir.
public class EvcilHayvan
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hayvanın adı zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Adı")]
    public string Ad { get; set; } = string.Empty;

    [Display(Name = "Türü")]
    public HayvanTuru Tur { get; set; }

    [StringLength(50)]
    [Display(Name = "Irkı")]
    public string? Irk { get; set; }

    [Display(Name = "Doğum Tarihi")]
    public DateOnly DogumTarihi { get; set; }

    [Range(0.01, 1000, ErrorMessage = "Kilo 0,01 ile 1000 kg arasında olmalıdır.")]
    [Precision(6, 2)]
    [Display(Name = "Kilo (kg)")]
    public decimal Kilo { get; set; }

    // İsteğe bağlı fotoğraf (wwwroot altındaki dosya yolu).
    [StringLength(250)]
    public string? FotografYolu { get; set; }

    // Hayvanın sahibi olan üyenin kullanıcı kimliği.
    // Yetkilendirmede kullanılacak: bir üye yalnızca kendi hayvanlarını görebilir.
    [Required]
    public string SahipId { get; set; } = string.Empty;
    public Kullanici? Sahip { get; set; }

    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
