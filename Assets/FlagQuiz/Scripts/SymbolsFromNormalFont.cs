using System.Text.RegularExpressions;
using TMPro;

namespace FlagQuiz
{
    /// <summary>
    /// Star Jedi draws some symbols as emblems or odd shapes. This shows those symbols in the
    /// normal font, in any text that uses it, including text that changes while playing.
    /// </summary>
    public class SymbolsFromNormalFont : ITextPreprocessor
    {
        // Rich text tags are matched first, so that they pass through unchanged.
        private static readonly Regex TagOrSymbol =
            new Regex(@"</?[a-zA-Z#][^<>]*>|[#$%&*+=@|<>_^~\[\]{}\\`]");

        private readonly string open;

        public SymbolsFromNormalFont(TMP_FontAsset normalFont) =>
            open = $"<font=\"{normalFont.name}\">";

        public string PreprocessText(string text) =>
            TagOrSymbol.Replace(text ?? "",
                match => match.Length > 1 ? match.Value : open + match.Value + "</font>");
    }
}
