using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models.ViewModels;

// Veteriner ekleme / düzenleme formunun modeli.
// Neden doğrudan Veteriner sınıfını kullanmıyoruz? Formda uzmanlık alanları ve hizmetler
// onay kutusu (checkbox) olarak seçiliyor; formdan sadece seçilenlerin Id'leri gelir.
// Bu Id listelerini ve ekranda gösterilecek seçenekleri taşımak için ayrı bir model gerekiyor.
public class VeterinerFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(50, ErrorMessage = "Ad en fazla 50 karakter olabilir.")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad zorunludur.")]
    [StringLength(50, ErrorMessage = "Soyad en fazla 50 karakter olabilir.")]
    public string Soyad { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20, ErrorMessage = "Telefon en fazla 20 karakter olabilir.")]
    public string? Telefon { get; set; }

    // Formda işaretlenen onay kutularının değerleri (Id'ler) bu listelere dolar.
    [Display(Name = "Uzmanlık Alanları")]
    public List<int> SeciliUzmanlikIdleri { get; set; } = new();

    [Display(Name = "Verebildiği Hizmetler")]
    public List<int> SeciliHizmetIdleri { get; set; } = new();

    // Onay kutularını çizmek için tüm seçenekler. Sadece ekranda gösterilir, formdan geri okunmaz.
    public List<UzmanlikAlani> TumUzmanliklar { get; set; } = new();
    public List<Hizmet> TumHizmetler { get; set; } = new();
}
