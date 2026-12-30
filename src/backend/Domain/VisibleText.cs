using System.Globalization;
using System.Text;

namespace Mms.Api.Domain;

public static class VisibleText
{
    public static bool IsValid(string? text, int limit, bool multiline = false)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Trim().Length > limit)
            return false;

        var visible = false;
        foreach (var rune in text.EnumerateRunes())
        {
            var category = Rune.GetUnicodeCategory(rune);
            if (category == UnicodeCategory.Control && (!multiline || rune.Value is not (9 or 10 or 13)))
                return false;
            if (!Rune.IsWhiteSpace(rune) && category is not (UnicodeCategory.Control or UnicodeCategory.Format
                or UnicodeCategory.OtherNotAssigned
                or UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark or UnicodeCategory.SpacingCombiningMark)
                && rune.Value is not (0x2800 or 0x115F or 0x1160 or 0x3164 or 0xFFA0))
                visible = true;
        }
        return visible;
    }

    public static string? Optional(string? text, int limit, bool multiline = false)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;
        return IsValid(text, limit, multiline) ? text.Trim() : throw new ArgumentException("Invalid profile text.");
    }

    public static string Require(string text, int limit) =>
        IsValid(text, limit) ? text.Trim() : throw new ArgumentException("Enter visible text.", nameof(text));
}
