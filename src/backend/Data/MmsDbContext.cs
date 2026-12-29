using Microsoft.EntityFrameworkCore;
using Mms.Api.Domain;

namespace Mms.Api.Data;

public sealed class MmsDbContext(DbContextOptions<MmsDbContext> options) : DbContext(options)
{
    public DbSet<Facility> Facilities => Set<Facility>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var facility = modelBuilder.Entity<Facility>();
        facility.ToTable("FACILITY", table =>
            table.HasCheckConstraint("CK_FACILITY_Single", "facility_id = 1"));
        facility.HasKey(f => f.FacilityId);
        facility.Property(f => f.FacilityId).HasColumnName("facility_id").ValueGeneratedNever();
        facility.Property(f => f.Name).HasColumnName("name");
        facility.Property(f => f.Location).HasColumnName("location");
        facility.HasData(new Facility { FacilityId = 1, Name = "Sample Facility", Location = "Amman" });
    }
}
