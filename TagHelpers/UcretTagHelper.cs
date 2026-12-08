using Microsoft.AspNetCore.Razor.TagHelpers;

namespace VeterinerKlinik.TagHelpers;

// <ucret deger="350" /> yazınca ekranda "350,00 ₺" üretir.
// Sınıf adındaki TagHelper eki etiketin adı olur: UcretTagHelper -> <ucret>.
public class UcretTagHelper : TagHelper
{
    public decimal Deger { get; set; }

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "span";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", "ucret");
        output.Content.SetContent($"{Deger:N2} ₺");
    }
}
