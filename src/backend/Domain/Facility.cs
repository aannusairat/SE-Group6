namespace Mms.Api.Domain;

public sealed class Facility
{
    public int FacilityId { get; init; }
    public required string Name { get; set; }
    public required string Location { get; set; }
}
