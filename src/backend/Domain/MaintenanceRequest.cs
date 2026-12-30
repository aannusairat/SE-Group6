namespace Mms.Api.Domain;

public enum RequestStatus { Pending, Approved, Rejected }

public sealed class MaintenanceRequest
{
    private MaintenanceRequest() { }

    public int Version { get; private set; } = 1;
    public int RequestId { get; private set; }
    public Guid? SubmissionId { get; private set; }
    public int ReviewCycle { get; private set; } = 1;
    public int EquipmentId { get; private set; }
    public int SubmittedBy { get; private set; }
    public int? ReviewedBy { get; private set; }
    public string Description { get; private set; } = "";
    public DateTime SubmittedAt { get; private set; }
    public DateTime? RespondedAt { get; private set; }
    public RequestStatus Status { get; private set; }
    public string? RejectionReason { get; private set; }
    public TimeSpan? ResponseTime => RespondedAt - SubmittedAt;

    public static MaintenanceRequest Submit(ActiveUser technician, int equipmentId, Guid submissionId, string description, DateTime utcNow)
    {
        if (technician.Role != UserRole.Technician)
            throw new InvalidOperationException("An active technician is required.");
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(equipmentId);
        if (submissionId == Guid.Empty)
            throw new ArgumentException("A submission ID is required.", nameof(submissionId));
        if (utcNow.Kind != DateTimeKind.Utc)
            throw new ArgumentException("UTC required.", nameof(utcNow));

        return new MaintenanceRequest
        {
            EquipmentId = equipmentId,
            SubmissionId = submissionId,
            SubmittedBy = technician.UserId,
            Description = ValidateText(description),
            SubmittedAt = utcNow,
            Status = RequestStatus.Pending
        };
    }

    public void Approve(ActiveUser supervisor, DateTime utcNow) =>
        Respond(supervisor, utcNow, RequestStatus.Approved, null);

    public void Reject(ActiveUser supervisor, DateTime utcNow, string reason) =>
        Respond(supervisor, utcNow, RequestStatus.Rejected, ValidateText(reason));

    private void Respond(ActiveUser supervisor, DateTime utcNow, RequestStatus decision, string? reason)
    {
        if (supervisor.Role != UserRole.Supervisor || Status != RequestStatus.Pending)
            throw new InvalidOperationException("Only a supervisor can review a pending request.");
        if (utcNow.Kind != DateTimeKind.Utc || utcNow < SubmittedAt)
            throw new ArgumentException("Invalid response timestamp.", nameof(utcNow));

        Version++;
        ReviewedBy = supervisor.UserId;
        RespondedAt = utcNow;
        Status = decision;
        RejectionReason = reason;
    }

    public static bool IsValidText(string? text) => VisibleText.IsValid(text, 2000, multiline: true);

    private static string ValidateText(string text) =>
        IsValidText(text) ? text.Trim() : throw new ArgumentException("Enter visible request text.", nameof(text));
}
