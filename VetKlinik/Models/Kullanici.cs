using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Models;

// Sisteme giriş yapan her kişi (admin, veteriner, hayvan sahibi) bir Kullanici'dır.
// IdentityUser'dan türettiğimiz için e-posta, şifre özeti (hash), telefon gibi alanlar hazır gelir;
// biz sadece ad ve soyad ekliyoruz.
public class Kullanici : IdentityUser
{
    [Required]
    [StringLength(50)]
    public string Ad { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string Soyad { get; set; } = string.Empty;

    // Hesaplanan alan: veritabanına yazılmaz.
    public string AdSoyad => $"{Ad} {Soyad}";

    // Kullanıcı hayvan sahibiyse (Uye) hayvanları.
    public ICollection<EvcilHayvan> EvcilHayvanlar { get; set; } = new List<EvcilHayvan>();
}
