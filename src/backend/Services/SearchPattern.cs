namespace Mms.Api.Services;

internal static class SearchPattern
{
    public const string Escape = @"\";

    // SQLite LIKE ignores the case of English letters. Escaping keeps the user's own wildcards literal.
    public static string? Contains(string? search) => search?.Trim() is { Length: > 0 } text
        ? "%" + text.Replace(Escape, @"\\").Replace("%", @"\%").Replace("_", @"\_") + "%"
        : null;
}
