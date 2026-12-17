using System.Text;

namespace GeoAssets.Api.Shared;

/// <summary>
/// The one Arabic normaliser (ADR-009 v1.1, FR-28; built in T-06, reused by T-08 and T-12 — nothing else normalises
/// Arabic). Rules as accepted for T-06 (task-specs T-06 Q5), the same as the G2 prototype's <c>norm()</c>:
/// Arabic-Indic (٠–٩) and Eastern Arabic-Indic (۰–۹) digits → 0–9; lower-cased (invariant); diacritics U+064B–U+065F
/// and U+0670 and tatweel U+0640 removed; أ/إ/آ → ا, ة → ه, ى → ي, ؤ → و, ئ → ي. Nothing is trimmed or collapsed.
/// Used only to compare and search: stored text is never replaced by its normalised form (FR-28).
/// </summary>
public static class ArabicText
{
    public static string Normalise(string text)
    {
        var result = new StringBuilder(text.Length);
        foreach (var c in text.ToLowerInvariant())
        {
            switch (c)
            {
                case >= '\u0660' and <= '\u0669': result.Append((char)('0' + (c - '\u0660'))); break;
                case >= '\u06F0' and <= '\u06F9': result.Append((char)('0' + (c - '\u06F0'))); break;
                case >= '\u064B' and <= '\u065F': break; // diacritics (tashkeel)
                case '\u0670': break;                    // superscript alef
                case '\u0640': break;                    // tatweel
                case 'أ' or 'إ' or 'آ': result.Append('ا'); break;
                case 'ة': result.Append('ه'); break;
                case 'ى': result.Append('ي'); break;
                case 'ؤ': result.Append('و'); break;
                case 'ئ': result.Append('ي'); break;
                default: result.Append(c); break;
            }
        }
        return result.ToString();
    }
}
