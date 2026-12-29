namespace Mms.Api.Domain;

public enum EquipmentStatus
{
    Operational,
    UnderMaintenance,
    OutOfService
}

public sealed class Equipment
{
    public int EquipmentId { get; init; }
    public int FacilityId { get; init; } = 1;
    public required string AssetTag { get; init; }
    public string Name { get; private set; } = "";
    public string? Description { get; private set; }
    public EquipmentStatus Status { get; private set; }

    public void UpdateDetails(string name, string? description)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
    }

    public void UpdateStatus(EquipmentStatus status)
    {
        if (!Enum.IsDefined(status))
            throw new ArgumentOutOfRangeException(nameof(status));
        Status = status;
    }
}
