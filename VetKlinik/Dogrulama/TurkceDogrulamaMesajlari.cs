using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace VetKlinik.Dogrulama;

// ASP.NET Core'un hazır doğrulama mesajları İngilizcedir (ör. "The Kilo (kg) field is required.").
// Modellerdeki kurallara çoğunlukla kendi Türkçe mesajımızı yazdık (ErrorMessage = "..."),
// ama bazı mesajlar bizim yazmadığımız yerlerden gelir:
//  1) Model binding mesajları: sayı kutusu boş bırakılınca veya sayı yerine harf gelince ("The value '' is invalid.").
//  2) Gizli [Required]: int, decimal, DateOnly gibi boş olamayan türler kendiliğinden zorunludur, mesajı İngilizcedir.
//  3) ErrorMessage yazılmamış kurallar (ör. [StringLength(50)]).
// Bu sınıf üçünü de Türkçe yapar. Program.cs'te AddControllersWithViews içinde çağrılır.
// (Tarayıcıdaki jQuery Validation'ın kendi mesajları için: wwwroot/js/dogrulama-tr.js)
public static class TurkceDogrulamaMesajlari
{
    public static void Ekle(MvcOptions options)
    {
        // 1) Model binding mesajları. deger: kutuya yazılan değer, alan: alanın ekrandaki adı.
        var mesajlar = options.ModelBindingMessageProvider;
        mesajlar.SetValueMustNotBeNullAccessor(_ => "Bu alan boş bırakılamaz.");
        mesajlar.SetAttemptedValueIsInvalidAccessor((deger, alan) => $"'{deger}' değeri {alan} için geçerli değil.");
        mesajlar.SetNonPropertyAttemptedValueIsInvalidAccessor(deger => $"'{deger}' değeri geçerli değil.");
        mesajlar.SetValueIsInvalidAccessor(deger => $"'{deger}' değeri geçerli değil.");
        mesajlar.SetUnknownValueIsInvalidAccessor(alan => $"{alan} için girilen değer geçerli değil.");
        mesajlar.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Girilen değer geçerli değil.");
        // Sayı alanları (int, decimal): tarayıcıya da gider (data-val-number), kutuya harf yazılınca görünür.
        mesajlar.SetValueMustBeANumberAccessor(alan => $"{alan} alanına bir sayı giriniz.");
        mesajlar.SetNonPropertyValueMustBeANumberAccessor(() => "Bu alana bir sayı giriniz.");
        mesajlar.SetMissingBindRequiredValueAccessor(alan => $"{alan} değeri gönderilmedi.");
        mesajlar.SetMissingKeyOrValueAccessor(() => "Değer zorunludur.");
        mesajlar.SetMissingRequestBodyRequiredValueAccessor(() => "İstek gövdesi boş olamaz.");

        // 2) ve 3): her alanın kuralları ilk kez okunurken aşağıdaki sınıf çalışır.
        options.ModelMetadataDetailsProviders.Add(new TurkceKuralMesajlari());
    }
}

// Bir alanın doğrulama kuralları (attribute'ları) okunurken çalışır ve mesajı olmayan kurallara Türkçe mesaj verir.
// Mesajdaki {0} yerine alanın ekrandaki adı ([Display(Name = "...")]) gelir; {1} ve {2} kuralın değerleridir.
public class TurkceKuralMesajlari : IValidationMetadataProvider
{
    public void CreateValidationMetadata(ValidationMetadataProviderContext context)
    {
        var kurallar = context.ValidationMetadata.ValidatorMetadata;

        // int, decimal, DateOnly, TimeOnly, enum gibi null olamayan türler zaten zorunludur.
        // ASP.NET Core bunlar için kendisi gizli bir [Required] ekler ama mesajı İngilizce olur.
        // Biz önce Türkçe mesajlı bir [Required] ekliyoruz; [Required] bulunca gizli olanı eklemez.
        var tur = context.Key.ModelType;
        if (context.Key.MetadataKind == ModelMetadataKind.Property
            && tur.IsValueType
            && Nullable.GetUnderlyingType(tur) is null
            && !kurallar.OfType<RequiredAttribute>().Any())
        {
            kurallar.Add(new RequiredAttribute());
        }

        foreach (var kural in kurallar.OfType<ValidationAttribute>())
        {
            // Mesajı kendimiz yazdıysak (ErrorMessage = "...") dokunmuyoruz.
            if (kural.ErrorMessage is not null || kural.ErrorMessageResourceName is not null)
            {
                continue;
            }

            string? mesaj = kural switch
            {
                RequiredAttribute => "{0} alanı zorunludur.",
                StringLengthAttribute { MinimumLength: > 0 } => "{0} en az {2}, en fazla {1} karakter olmalıdır.",
                StringLengthAttribute => "{0} en fazla {1} karakter olabilir.",
                RangeAttribute => "{0} {1} ile {2} arasında olmalıdır.",
                _ => null
            };

            if (mesaj is not null)
            {
                kural.ErrorMessage = mesaj;
            }
        }
    }
}
