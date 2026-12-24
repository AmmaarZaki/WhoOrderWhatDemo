using PdfSharp.Fonts;
using PdfSharp.WPFonts;

namespace WhoOrderWhat.Service.Documents;

/// <summary>
/// Serves the document font from the Segoe WP faces embedded in the PDFsharp package.
/// Without this, PDFsharp resolves fonts through the host OS, which has none installed
/// in a typical Linux container.
/// </summary>
internal sealed class EmbeddedFontResolver : IFontResolver
{
    public const string FamilyName = "Segoe WP";

    private const string RegularFaceName = "SegoeWP#Regular";
    private const string BoldFaceName = "SegoeWP#Bold";

    private static readonly Lazy<EmbeddedFontResolver> Registration = new(() =>
    {
        var resolver = new EmbeddedFontResolver();
        GlobalFontSettings.FontResolver ??= resolver;
        return resolver;
    });

    /// <summary>Registers the resolver once per process. PDFsharp rejects a second, different resolver.</summary>
    public static void EnsureRegistered() => _ = Registration.Value;

    public FontResolverInfo ResolveTypeface(string familyName, bool isBold, bool isItalic) =>
        new(isBold ? BoldFaceName : RegularFaceName);

    public byte[] GetFont(string faceName) =>
        faceName == BoldFaceName ? FontDataHelper.SegoeWPBold : FontDataHelper.SegoeWP;
}
