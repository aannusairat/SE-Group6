using Microsoft.EntityFrameworkCore;
using Mms.Api.Domain;

namespace Mms.Api.Data;

public sealed class MmsDbContext(DbContextOptions<MmsDbContext> options) : DbContext(options)
{
    public DbSet<Facility> Facilities => Set<Facility>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Equipment> Equipment => Set<Equipment>();
    public DbSet<MaintenanceRequest> MaintenanceRequests => Set<MaintenanceRequest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var facility = modelBuilder.Entity<Facility>();
        facility.ToTable("FACILITY", table =>
        {
            table.HasCheckConstraint("CK_FACILITY_Single", "facility_id = 1");
            table.HasCheckConstraint("CK_FACILITY_Version", "version > 0");
        });
        facility.Property(f => f.Version).HasColumnName("version").HasDefaultValue(1).IsConcurrencyToken();
        facility.HasKey(f => f.FacilityId);
        facility.Property(f => f.FacilityId).HasColumnName("facility_id").ValueGeneratedNever();
        facility.Property(f => f.Name).HasColumnName("name");
        facility.Property(f => f.Location).HasColumnName("location");
        facility.HasData(new Facility { FacilityId = 1, Name = "Sample Facility", Location = "Amman" });

        var equipment = modelBuilder.Entity<Equipment>();
        equipment.ToTable("EQUIPMENT", table =>
        {
            table.HasCheckConstraint("CK_EQUIPMENT_Version", "version > 0");
            table.HasCheckConstraint("CK_EQUIPMENT_Tag", "length(trim(asset_tag)) BETWEEN 1 AND 64 AND asset_tag = trim(asset_tag)");
            table.HasCheckConstraint("CK_EQUIPMENT_Name", "length(trim(name)) BETWEEN 1 AND 100");
            table.HasCheckConstraint("CK_EQUIPMENT_Description", "length(description) <= 2000");
            table.HasCheckConstraint("CK_EQUIPMENT_Status", "status IN ('Operational', 'UnderMaintenance', 'OutOfService')");
        });
        equipment.Property(e => e.Version).HasColumnName("version").HasDefaultValue(1).IsConcurrencyToken();
        equipment.HasKey(e => e.EquipmentId);
        equipment.Property(e => e.EquipmentId).HasColumnName("equipment_id");
        equipment.Property(e => e.FacilityId).HasColumnName("facility_id");
        equipment.HasOne<Facility>().WithMany().HasForeignKey(e => e.FacilityId).OnDelete(DeleteBehavior.Restrict);
        equipment.Property(e => e.AssetTag).HasColumnName("asset_tag").HasMaxLength(64).UseCollation("NOCASE");
        equipment.HasIndex(e => e.AssetTag).IsUnique();
        equipment.Property(e => e.Name).HasColumnName("name").HasMaxLength(100);
        equipment.Property(e => e.Description).HasColumnName("description").HasMaxLength(2000);
        equipment.Property(e => e.Status).HasColumnName("status").HasConversion<string>();

        var request = modelBuilder.Entity<MaintenanceRequest>();
        request.ToTable("MAINTENANCE_REQUEST", table =>
        {
            table.HasCheckConstraint("CK_REQUEST_Cycle", "review_cycle > 0");
            table.HasCheckConstraint("CK_REQUEST_Version", "version > 0");
            table.HasCheckConstraint("CK_REQUEST_Description", "length(trim(description)) BETWEEN 1 AND 2000");
            table.HasCheckConstraint("CK_REQUEST_State", """
                (status = 'Pending' AND reviewed_by IS NULL AND responded_at IS NULL AND rejection_reason IS NULL)
                OR (status IN ('Approved', 'Rejected') AND reviewed_by IS NOT NULL
                    AND responded_at IS NOT NULL AND responded_at >= submitted_at
                    AND ((status = 'Approved' AND rejection_reason IS NULL)
                        OR (status = 'Rejected' AND rejection_reason IS NOT NULL
                            AND length(trim(rejection_reason)) BETWEEN 1 AND 2000)))
                """);
        });
        request.Property(r => r.Version).HasColumnName("version").HasDefaultValue(1).IsConcurrencyToken();
        request.Property(r => r.ReviewCycle).HasColumnName("review_cycle").HasDefaultValue(1).IsConcurrencyToken();
        request.Property(r => r.SubmissionId).HasColumnName("submission_id");
        request.HasIndex(r => new { r.SubmittedBy, r.SubmissionId }).IsUnique().HasFilter("submission_id IS NOT NULL");
        request.HasKey(r => r.RequestId);
        request.Property(r => r.RequestId).HasColumnName("request_id");
        request.Property(r => r.EquipmentId).HasColumnName("equipment_id");
        request.Property(r => r.SubmittedBy).HasColumnName("submitted_by");
        request.Property(r => r.ReviewedBy).HasColumnName("reviewed_by");
        request.HasOne<Equipment>().WithMany().HasForeignKey(r => r.EquipmentId).OnDelete(DeleteBehavior.Restrict);
        request.HasOne<User>().WithMany().HasForeignKey(r => r.SubmittedBy).OnDelete(DeleteBehavior.Restrict);
        request.HasOne<User>().WithMany().HasForeignKey(r => r.ReviewedBy).OnDelete(DeleteBehavior.Restrict);
        request.Property(r => r.Description).HasColumnName("description").HasMaxLength(2000);
        request.Property(r => r.RejectionReason).HasColumnName("rejection_reason").HasMaxLength(2000);
        request.Property(r => r.Status).HasColumnName("status").HasConversion<string>().IsConcurrencyToken();
        request.Property(r => r.SubmittedAt).HasColumnName("submitted_at")
            .HasConversion(value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
        request.Property(r => r.RespondedAt).HasColumnName("responded_at")
            .HasConversion<DateTime>(value => value!.Value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
        request.Ignore(r => r.ResponseTime);
        request.HasIndex(r => new { r.SubmittedBy, r.RequestId });

        var user = modelBuilder.Entity<User>();
        user.ToTable("USERS", table =>
        {
            table.HasCheckConstraint("CK_USERS_Version", "version > 0");
            table.HasCheckConstraint("CK_USERS_Role", "role IN ('Administrator', 'Supervisor', 'Technician')");
            table.HasCheckConstraint("CK_USERS_Active", "is_active IN (0, 1)");
            table.HasCheckConstraint("CK_USERS_Name", "length(trim(full_name)) BETWEEN 1 AND 100");
            table.HasCheckConstraint("CK_USERS_Email", "length(email) BETWEEN 3 AND 254 AND email = lower(trim(email))");
            table.HasCheckConstraint("CK_USERS_Hash", "length(password_hash) > 0");
        });
        user.Property(u => u.Version).HasColumnName("version").HasDefaultValue(1).IsConcurrencyToken();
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
