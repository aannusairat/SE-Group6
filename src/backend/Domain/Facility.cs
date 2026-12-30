namespace Mms.Api.Domain;

public sealed record FacilityProfile(string Name, string Location, string? Description,
    string? ContactEmail, string? ContactPhone);

public sealed class Facility
{
    public int Version { get; private set; } = 1;
    public int FacilityId { get; init; }
    public required string Name { get; set; }
    public required string Location { get; set; }

    public string? Description { get; private set; }
    public string? ContactEmail { get; private set; }
    public string? ContactPhone { get; private set; }

    // Returns false and keeps the version when the normalized values are unchanged.
    public bool UpdateDetails(FacilityProfile profile)
    {
        var before = (Name, Location, Description, ContactEmail, ContactPhone);
        Name = VisibleText.Require(profile.Name, 150);
        Location = VisibleText.Require(profile.Location, 200);
        Description = VisibleText.Optional(profile.Description, 2000, multiline: true);
        ContactEmail = VisibleText.Optional(profile.ContactEmail, 254);
        ContactPhone = VisibleText.Optional(profile.ContactPhone, 30);
        if (before == (Name, Location, Description, ContactEmail, ContactPhone))
            return false;
        Version++;
        return true;
    }
}
