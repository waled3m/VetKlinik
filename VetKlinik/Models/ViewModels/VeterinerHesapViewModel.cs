using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models.ViewModels;

// Admin'in bir veterinere giriş hesabı açtığı sayfanın modeli.
// Veteriner bu hesapla giriş yapınca kendi randevularını görür, onaylar ve muayene notu yazar.
public class VeterinerHesapViewModel
{
    // ---------- Sayfada gösterilen bilgiler (formdan okunmaz) ----------
    public int VeterinerId { get; set; }
    public string VeterinerAdSoyad { get; set; } = string.Empty;

    // Veterinerin zaten bir hesabı varsa e-postası (o zaman form yerine bu gösterilir), yoksa null.
    public string? MevcutHesapEposta { get; set; }

    // ---------- Yeni hesap formu ----------
    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz.")]
    [Display(Name = "E-posta")]
    public string Eposta { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Sifre { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre tekrarı zorunludur.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Sifre), ErrorMessage = "Şifreler aynı değil.")]
    [Display(Name = "Şifre (tekrar)")]
    public string SifreTekrar { get; set; } = string.Empty;
}
