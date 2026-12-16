namespace VetKlinik.Models.ViewModels;

// Ana sayfada gösterilen veriler: klinik bilgileri, öne çıkan hizmetler ve veteriner kadrosu.
// Sayfa birden fazla tablodan veri gösterdiği için tek bir model sınıfında topluyoruz.
public class AnaSayfaViewModel
{
    // Klinik kaydı yoksa (veritabanı boşsa) null olabilir; sayfa o zaman iletişim bölümünü gizler.
    public Klinik? Klinik { get; set; }

    public List<Hizmet> Hizmetler { get; set; } = new();

    public List<Veteriner> Veterinerler { get; set; } = new();
}
