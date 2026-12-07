using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;



// Bir evcil hayvana yapılan aşının kaydı.
public class AsiKaydi
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Aşı Adı")]
    public string AsiAdi { get; set; } = string.Empty;

    [Display(Name = "Yapıldığı Tarih")]
    public DateOnly UygulamaTarihi { get; set; }

    // Boş olabilir: tek dozluk aşılarda sonraki doz yoktur.
    [Display(Name = "Sonraki Doz Tarihi")]
    public DateOnly? SonrakiDozTarihi { get; set; }

    [StringLength(500)]
    public string? Not { get; set; }
}
