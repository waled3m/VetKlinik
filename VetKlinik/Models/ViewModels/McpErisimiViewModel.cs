namespace VetKlinik.Models.ViewModels;

// "Yapay Zekâ (MCP)" sayfasının verileri.
public class McpErisimiViewModel
{
    // Aktif anahtarın oluşturulma zamanı; anahtar yoksa null.
    public DateTime? AnahtarTarihi { get; set; }

    // Yeni oluşturulan anahtar. Sadece oluşturulduğu cevapta doludur (bir kez gösterilir, saklanmaz).
    public string? YeniAnahtar { get; set; }

    // MCP sunucusunun adresi, ör. http://localhost:5267/mcp
    public string SunucuAdresi { get; set; } = string.Empty;
}
