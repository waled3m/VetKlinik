using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

// Klinikte görev yapan veteriner hekim.
public class Veteriner
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(50)]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad zorunludur.")]
    [StringLength(50)]
    public string Soyad { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20)]
    public string? Telefon { get; set; }

    // Veterinerin sisteme giriş yaptığı kullanıcı hesabı.
    // Identity (kullanıcı sistemi) bir sonraki adımda eklenecek; şimdilik sadece kimlik numarasını tutuyoruz.
    public string? KullaniciId { get; set; }

    // Hesaplanan alan: veritabanına yazılmaz.
    [Display(Name = "Ad Soyad")]
    public string AdSoyad => $"{Ad} {Soyad}";

    // Çoka-çok ilişkiler
    public ICollection<UzmanlikAlani> UzmanlikAlanlari { get; set; } = new List<UzmanlikAlani>();
    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();

    // Bire-çok ilişkiler
    public ICollection<MusaitlikSaati> MusaitlikSaatleri { get; set; } = new List<MusaitlikSaati>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
