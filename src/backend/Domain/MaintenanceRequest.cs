using System.Globalization;
using System.Text;

namespace Mms.Api.Domain;

public enum RequestStatus { Pending, Approved, Rejected }

public sealed class MaintenanceRequest
{
    private MaintenanceRequest() { }

    public int RequestId { get; private set; }
    public int EquipmentId { get; private set; }
    public int SubmittedBy { get; private set; }
    public int? ReviewedBy { get; private set; }
    public string Description { get; private set; } = "";
    public DateTime SubmittedAt { get; private set; }
    public DateTime? RespondedAt { get; private set; }
    public RequestStatus Status { get; private set; }
    public string? RejectionReason { get; private set; }
    public TimeSpan? ResponseTime => RespondedAt - SubmittedAt;

    public static MaintenanceRequest Submit(User technician, int equipmentId, string description, DateTime utcNow)
    {
        if (!technician.IsActive || technician.Role != UserRole.Technician)
            throw new InvalidOperationException("An active technician is required.");
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(equipmentId);
        if (utcNow.Kind != DateTimeKind.Utc)
            throw new ArgumentException("UTC required.", nameof(utcNow));

        return new MaintenanceRequest
        {
            EquipmentId = equipmentId,
            SubmittedBy = technician.UserId,
            Description = ValidateText(description),
            SubmittedAt = utcNow,
            Status = RequestStatus.Pending
        };
    }

    public void Approve(User supervisor, DateTime utcNow) =>
        Respond(supervisor, utcNow, RequestStatus.Approved, null);

    public void Reject(User supervisor, DateTime utcNow, string reason) =>
        Respond(supervisor, utcNow, RequestStatus.Rejected, ValidateText(reason));

    private void Respond(User supervisor, DateTime utcNow, RequestStatus decision, string? reason)
    {
        if (!supervisor.IsActive || supervisor.Role != UserRole.Supervisor || Status != RequestStatus.Pending)
            throw new InvalidOperationException("Only a supervisor can review a pending request.");
        if (utcNow.Kind != DateTimeKind.Utc || utcNow < SubmittedAt)
            throw new ArgumentException("Invalid response timestamp.", nameof(utcNow));

        ReviewedBy = supervisor.UserId;
        RespondedAt = utcNow;
        Status = decision;
        RejectionReason = reason;
    }

    public static bool IsValidText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Trim().Length > 2000)
            return false;

        var visible = false;
        foreach (var rune in text.EnumerateRunes())
        {
            var category = Rune.GetUnicodeCategory(rune);
            if (category == UnicodeCategory.Control && rune.Value is not (9 or 10 or 13))
                return false;
            if (!Rune.IsWhiteSpace(rune) && category is not (UnicodeCategory.Control or UnicodeCategory.Format
                or UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark or UnicodeCategory.SpacingCombiningMark)
                && rune.Value is not (0x2800 or 0x115F or 0x1160 or 0x3164 or 0xFFA0))
                visible = true;
        }
        return visible;
    }

    private static string ValidateText(string text) =>
        IsValidText(text) ? text.Trim() : throw new ArgumentException("Enter visible request text.", nameof(text));
}
