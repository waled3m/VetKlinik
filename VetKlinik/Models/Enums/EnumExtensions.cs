using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace VetKlinik.Models.Enums;

// Enum değerinin ekranda gösterilecek adını verir.
// Örn: HayvanTuru.Kopek -> "Köpek" (Display attribute'undaki isim). Attribute yoksa enum'un kendi adı.
public static class EnumExtensions
{
    public static string GorunenAd(this Enum deger)
    {
        var uye = deger.GetType().GetMember(deger.ToString()).First();
        var ozellik = uye.GetCustomAttribute<DisplayAttribute>();
        return ozellik?.Name ?? deger.ToString();
    }
}
