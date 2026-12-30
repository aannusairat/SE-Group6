namespace Mms.Api.Domain;

public sealed class Facility
{
    public int Version { get; private set; } = 1;
    public int FacilityId { get; init; }
    public required string Name { get; set; }
    public required string Location { get; set; }

    public void UpdateDetails(string name, string location)
    {
        var validName = VisibleText.Require(name, 100);
        Location = VisibleText.Require(location, 200);
        Name = validName;
        Version++;
    }
}
