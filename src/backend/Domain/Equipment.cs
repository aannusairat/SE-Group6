namespace Mms.Api.Domain;

public enum EquipmentStatus
{
    Operational,
    UnderMaintenance,
    OutOfService
}

public sealed record EquipmentProfile(string Name, string? Description, EquipmentStatus Status,
    string? Category, string? Manufacturer, string? Model, string? SerialNumber, DateOnly? InstallationDate,
    string? Location);

public sealed class Equipment
{
    public int Version { get; private set; } = 1;
    public int EquipmentId { get; init; }
    public int FacilityId { get; init; } = 1;
    public required string AssetTag { get; init; }
    public string Name { get; private set; } = "";
    public string? Description { get; private set; }
    public EquipmentStatus Status { get; private set; }

    public string? Category { get; private set; }
    public string? Manufacturer { get; private set; }
    public string? Model { get; private set; }
    public string? SerialNumber { get; private set; }
    public DateOnly? InstallationDate { get; private set; }
    public string? Location { get; private set; }
    public DateTime? RegisteredAt { get; private init; }

    public static Equipment Register(string tag, EquipmentProfile profile, DateTime utcNow)
    {
        var item = new Equipment { AssetTag = tag, RegisteredAt = utcNow };
        item.SetDetails(profile);
        return item;
    }

    public bool CanUpdate(EquipmentProfile profile) =>
        (Category is null || !string.IsNullOrWhiteSpace(profile.Category))
        && (Location is null || !string.IsNullOrWhiteSpace(profile.Location));

    // Returns false and keeps the version when the normalized values are unchanged.
    public bool Update(EquipmentProfile profile)
    {
        if (!CanUpdate(profile))
            throw new ArgumentException("Category and location cannot be cleared.");
        var before = (Name, Description, Status, Category, Location, Manufacturer, Model, SerialNumber, InstallationDate);
        SetDetails(profile);
        if (before == (Name, Description, Status, Category, Location, Manufacturer, Model, SerialNumber, InstallationDate))
            return false;
        Version++;
        return true;
    }

    private void SetDetails(EquipmentProfile profile)
    {
        if (!Enum.IsDefined(profile.Status))
            throw new ArgumentOutOfRangeException(nameof(profile));
        Name = VisibleText.Require(profile.Name, 150);
        Description = VisibleText.Optional(profile.Description, 2000, multiline: true);
        Status = profile.Status;
        Category = RegisteredAt is null ? VisibleText.Optional(profile.Category, 100) : VisibleText.Require(profile.Category!, 100);
        Location = RegisteredAt is null ? VisibleText.Optional(profile.Location, 200) : VisibleText.Require(profile.Location!, 200);
        Manufacturer = VisibleText.Optional(profile.Manufacturer, 100);
        Model = VisibleText.Optional(profile.Model, 100);
        SerialNumber = VisibleText.Optional(profile.SerialNumber, 100);
        InstallationDate = profile.InstallationDate;
    }
}
