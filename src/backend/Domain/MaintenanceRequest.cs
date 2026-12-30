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
    public string Description { get; private set; } = "";
    public DateTime SubmittedAt { get; private set; }
    public RequestStatus Status { get; private set; }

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

    // Each transition returns the event that records it. Save both in one transaction.
    public ActivityLog Approve(ActiveUser supervisor, DateTime lastChange, DateTime utcNow) =>
        Decide(supervisor, lastChange, utcNow, RequestStatus.Approved, null);

    public ActivityLog Reject(ActiveUser supervisor, DateTime lastChange, DateTime utcNow, string reason) =>
        Decide(supervisor, lastChange, utcNow, RequestStatus.Rejected, ValidateText(reason));

    public ActivityLog Reopen(ActiveUser supervisor, DateTime lastChange, DateTime utcNow, string reason)
    {
        if (Status == RequestStatus.Pending)
            throw new InvalidOperationException("Only a decided request can be reopened.");
        RequireSupervisor(supervisor, lastChange, utcNow);
        var text = ValidateText(reason);

        Version++;
        ReviewCycle++;
        Status = RequestStatus.Pending;
        return ActivityLog.ForRequest(supervisor, utcNow, ActivityType.RequestReopened, this, text);
    }

    private ActivityLog Decide(ActiveUser supervisor, DateTime lastChange, DateTime utcNow, RequestStatus decision, string? reason)
    {
        if (Status != RequestStatus.Pending)
            throw new InvalidOperationException("Only a pending request can be reviewed.");
        RequireSupervisor(supervisor, lastChange, utcNow);

        Version++;
        Status = decision;
        var type = decision == RequestStatus.Approved ? ActivityType.RequestApproved : ActivityType.RequestRejected;
        return ActivityLog.ForRequest(supervisor, utcNow, type, this, reason);
    }

    private static void RequireSupervisor(ActiveUser supervisor, DateTime lastChange, DateTime utcNow)
    {
        if (supervisor.Role != UserRole.Supervisor)
            throw new InvalidOperationException("An active supervisor is required.");
        if (utcNow.Kind != DateTimeKind.Utc || utcNow < lastChange)
            throw new ArgumentException("Invalid review timestamp.", nameof(utcNow));
    }

    public static bool IsValidText(string? text) => VisibleText.IsValid(text, 2000, multiline: true);

    private static string ValidateText(string text) =>
        IsValidText(text) ? text.Trim() : throw new ArgumentException("Enter visible request text.", nameof(text));
}
