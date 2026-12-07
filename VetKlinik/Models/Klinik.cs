using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

// Klinik bilgileri ve çalışma saatleri.
// Projede tek klinik vardır (ödevde kabul ediliyor), bu tabloda tek satır bulunur.
public class Klinik
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Klinik Adı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Adres { get; set; }

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20)]
    public string? Telefon { get; set; }

    [Display(Name = "Açılış Saati")]
    public TimeOnly AcilisSaati { get; set; }

    [Display(Name = "Kapanış Saati")]
    public TimeOnly KapanisSaati { get; set; }
}
