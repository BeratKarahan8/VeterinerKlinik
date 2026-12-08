using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VeterinerKlinik.Validation;

// Ad alanları büyük harfle başlamalı. Hem sunucuda hem tarayıcıda çalışır.
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public class BuyukHarfleBaslarAttribute : ValidationAttribute, IClientModelValidator
{
    public BuyukHarfleBaslarAttribute() : base("{0} büyük harfle başlamalıdır.") { }

    // Boş değeri [Required] yakalasın diye burada true dönüyoruz.
    public override bool IsValid(object? value)
    {
        if (value is not string metin || metin.Length == 0)
            return true;
        return char.IsUpper(metin[0]);
    }

    // data-val-buyukharf attribute'ü, wwwroot/js/dogrulama.js içindeki kurala bağlanır.
    public void AddValidation(ClientModelValidationContext context)
    {
        context.Attributes.TryAdd("data-val", "true");
        context.Attributes.TryAdd("data-val-buyukharf", FormatErrorMessage(context.ModelMetadata.GetDisplayName()));
    }
}
