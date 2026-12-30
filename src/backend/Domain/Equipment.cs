namespace Mms.Api.Domain;

public enum EquipmentStatus
{
    Operational,
    UnderMaintenance,
    OutOfService
}

public sealed class Equipment
{
    public int Version { get; private set; } = 1;
    public int EquipmentId { get; init; }
    public int FacilityId { get; init; } = 1;
    public required string AssetTag { get; init; }
    public string Name { get; private set; } = "";
    public string? Description { get; private set; }
    public EquipmentStatus Status { get; private set; }

    public static Equipment Register(string tag, string name, string? description, EquipmentStatus status)
    {
        var item = new Equipment { AssetTag = tag };
        item.SetDetails(name, description, status);
        return item;
    }

    public void Update(string name, string? description, EquipmentStatus status)
    {
        SetDetails(name, description, status);
        Version++;
    }

    private void SetDetails(string name, string? description, EquipmentStatus status)
    {
        if (!Enum.IsDefined(status))
            throw new ArgumentOutOfRangeException(nameof(status));
        Name = VisibleText.Require(name, 100);
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        Status = status;
    }
}
