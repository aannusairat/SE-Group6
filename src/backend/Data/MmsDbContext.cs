using Microsoft.EntityFrameworkCore;
using Mms.Api.Domain;

namespace Mms.Api.Data;

public sealed class MmsDbContext(DbContextOptions<MmsDbContext> options) : DbContext(options)
{
    public DbSet<Facility> Facilities => Set<Facility>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Equipment> Equipment => Set<Equipment>();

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

        var equipment = modelBuilder.Entity<Equipment>();
        equipment.ToTable("EQUIPMENT", table =>
        {
            table.HasCheckConstraint("CK_EQUIPMENT_Tag", "length(trim(asset_tag)) BETWEEN 1 AND 64 AND asset_tag = trim(asset_tag)");
            table.HasCheckConstraint("CK_EQUIPMENT_Name", "length(trim(name)) BETWEEN 1 AND 100");
            table.HasCheckConstraint("CK_EQUIPMENT_Description", "length(description) <= 2000");
            table.HasCheckConstraint("CK_EQUIPMENT_Status", "status IN ('Operational', 'UnderMaintenance', 'OutOfService')");
        });
        equipment.HasKey(e => e.EquipmentId);
        equipment.Property(e => e.EquipmentId).HasColumnName("equipment_id");
        equipment.Property(e => e.FacilityId).HasColumnName("facility_id");
        equipment.HasOne<Facility>().WithMany().HasForeignKey(e => e.FacilityId).OnDelete(DeleteBehavior.Restrict);
        equipment.Property(e => e.AssetTag).HasColumnName("asset_tag").HasMaxLength(64).UseCollation("NOCASE");
        equipment.HasIndex(e => e.AssetTag).IsUnique();
        equipment.Property(e => e.Name).HasColumnName("name").HasMaxLength(100);
        equipment.Property(e => e.Description).HasColumnName("description").HasMaxLength(2000);
        equipment.Property(e => e.Status).HasColumnName("status").HasConversion<string>();

        var user = modelBuilder.Entity<User>();
        user.ToTable("USERS", table =>
        {
            table.HasCheckConstraint("CK_USERS_Role", "role IN ('Administrator', 'Supervisor', 'Technician')");
            table.HasCheckConstraint("CK_USERS_Active", "is_active IN (0, 1)");
            table.HasCheckConstraint("CK_USERS_Name", "length(trim(full_name)) BETWEEN 1 AND 100");
            table.HasCheckConstraint("CK_USERS_Email", "length(email) BETWEEN 3 AND 254 AND email = lower(trim(email))");
            table.HasCheckConstraint("CK_USERS_Hash", "length(password_hash) > 0");
        });
        user.HasKey(u => u.UserId);
        user.Property(u => u.UserId).HasColumnName("user_id");
        user.Property(u => u.FullName).HasColumnName("full_name").HasMaxLength(100);
        user.Property(u => u.Email).HasColumnName("email").HasMaxLength(254);
        user.HasIndex(u => u.Email).IsUnique();
        user.Property(u => u.PasswordHash).HasColumnName("password_hash");
        user.Property(u => u.Role).HasColumnName("role").HasConversion<string>();
        user.Property(u => u.IsActive).HasColumnName("is_active");
    }
}
