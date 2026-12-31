namespace Mms.Api.Domain;

public sealed class Alert
{
    public const int MaximumMessageLength = 500;

    private Alert() { }

    public int AlertId { get; private set; }
    public int ReadingId { get; private set; }
    // Keeps the value and threshold of that moment.
    public string Message { get; private set; } = string.Empty;
    public DateTime GeneratedAt { get; private set; }

    internal static Alert Create(string message, DateTime generatedAt) =>
        new() { Message = VisibleText.Require(message, MaximumMessageLength), GeneratedAt = generatedAt };
}
