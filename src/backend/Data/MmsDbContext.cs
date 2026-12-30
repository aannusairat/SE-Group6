using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Mms.Api.Domain;

namespace Mms.Api.Data;

public sealed class MmsDbContext(DbContextOptions<MmsDbContext> options) : DbContext(options)
{
    // The mapping rejects changed events. Deletion needs its own check (BR-13).
    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default) =>
        ChangeTracker.Entries<ActivityLog>().Any(e => e.State == EntityState.Deleted)
            ? throw new InvalidOperationException("Activity events cannot be deleted.")
            : base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);

    public DbSet<Facility> Facilities => Set<Facility>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Equipment> Equipment => Set<Equipment>();
    public DbSet<MaintenanceRequest> MaintenanceRequests => Set<MaintenanceRequest>();
    public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var facility = modelBuilder.Entity<Facility>();
        facility.ToTable("FACILITY", table =>
        {
            table.HasCheckConstraint("CK_FACILITY_Single", "facility_id = 1");
            table.HasCheckConstraint("CK_FACILITY_Description", "length(description) <= 2000");
            table.HasCheckConstraint("CK_FACILITY_ContactEmail", "length(contact_email) <= 254");
            table.HasCheckConstraint("CK_FACILITY_ContactPhone", "length(contact_phone) <= 30");
            table.HasCheckConstraint("CK_FACILITY_Name", "length(trim(name)) BETWEEN 1 AND 150");
            table.HasCheckConstraint("CK_FACILITY_Location", "length(trim(location)) BETWEEN 1 AND 200");
            table.HasCheckConstraint("CK_FACILITY_Version", "version > 0");
        });
        facility.Property(f => f.Description).HasColumnName("description").HasMaxLength(2000);
        facility.Property(f => f.ContactEmail).HasColumnName("contact_email").HasMaxLength(254);
        facility.Property(f => f.ContactPhone).HasColumnName("contact_phone").HasMaxLength(30);
        facility.Property(f => f.Version).HasColumnName("version").HasDefaultValue(1).IsConcurrencyToken();
        facility.HasKey(f => f.FacilityId);
        facility.Property(f => f.FacilityId).HasColumnName("facility_id").ValueGeneratedNever();
        facility.Property(f => f.Name).HasColumnName("name").HasMaxLength(150);
        facility.Property(f => f.Location).HasColumnName("location").HasMaxLength(200);
        facility.HasData(new Facility { FacilityId = 1, Name = "Sample Facility", Location = "Amman" });

        var equipment = modelBuilder.Entity<Equipment>();
        equipment.ToTable("EQUIPMENT", table =>
        {
            table.HasCheckConstraint("CK_EQUIPMENT_Category", "length(category) <= 100");
            table.HasCheckConstraint("CK_EQUIPMENT_Manufacturer", "length(manufacturer) <= 100");
            table.HasCheckConstraint("CK_EQUIPMENT_Model", "length(model) <= 100");
            table.HasCheckConstraint("CK_EQUIPMENT_SerialNumber", "length(serial_number) <= 100");
            table.HasCheckConstraint("CK_EQUIPMENT_Location", "length(location) <= 200");
            table.HasCheckConstraint("CK_EQUIPMENT_Registration",
                "registered_at IS NULL OR (category IS NOT NULL AND length(trim(category)) > 0 AND location IS NOT NULL AND length(trim(location)) > 0)");
            table.HasCheckConstraint("CK_EQUIPMENT_Version", "version > 0");
            table.HasCheckConstraint("CK_EQUIPMENT_Tag", "length(trim(asset_tag)) BETWEEN 1 AND 64 AND asset_tag = trim(asset_tag)");
            table.HasCheckConstraint("CK_EQUIPMENT_Name", "length(trim(name)) BETWEEN 1 AND 150");
            table.HasCheckConstraint("CK_EQUIPMENT_Description", "length(description) <= 2000");
            table.HasCheckConstraint("CK_EQUIPMENT_Status", "status IN ('Operational', 'UnderMaintenance', 'OutOfService')");
        });
        equipment.Property(e => e.Category).HasColumnName("category").HasMaxLength(100);
        equipment.Property(e => e.Manufacturer).HasColumnName("manufacturer").HasMaxLength(100);
        equipment.Property(e => e.Model).HasColumnName("model").HasMaxLength(100);
        equipment.Property(e => e.SerialNumber).HasColumnName("serial_number").HasMaxLength(100);
        equipment.Property(e => e.InstallationDate).HasColumnName("installation_date");
        equipment.Property(e => e.Location).HasColumnName("location").HasMaxLength(200);
        equipment.Property(e => e.RegisteredAt).HasColumnName("registered_at")
            .HasConversion<DateTime>(value => value!.Value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
        equipment.Property(e => e.Version).HasColumnName("version").HasDefaultValue(1).IsConcurrencyToken();
        equipment.HasKey(e => e.EquipmentId);
        equipment.Property(e => e.EquipmentId).HasColumnName("equipment_id");
        equipment.Property(e => e.FacilityId).HasColumnName("facility_id");
        equipment.HasOne<Facility>().WithMany().HasForeignKey(e => e.FacilityId).OnDelete(DeleteBehavior.Restrict);
        equipment.Property(e => e.AssetTag).HasColumnName("asset_tag").HasMaxLength(64).UseCollation("NOCASE");
        equipment.HasIndex(e => e.AssetTag).IsUnique();
        equipment.Property(e => e.Name).HasColumnName("name").HasMaxLength(150);
        equipment.Property(e => e.Description).HasColumnName("description").HasMaxLength(2000);
        equipment.Property(e => e.Status).HasColumnName("status").HasConversion<string>();

        var request = modelBuilder.Entity<MaintenanceRequest>();
        request.ToTable("MAINTENANCE_REQUEST", table =>
        {
            table.HasCheckConstraint("CK_REQUEST_Cycle", "review_cycle > 0");
            table.HasCheckConstraint("CK_REQUEST_Version", "version > 0");
            table.HasCheckConstraint("CK_REQUEST_Description", "length(trim(description)) BETWEEN 1 AND 2000");
            table.HasCheckConstraint("CK_REQUEST_Status", "status IN ('Pending', 'Approved', 'Rejected')");
        });
        request.Property(r => r.Version).HasColumnName("version").HasDefaultValue(1).IsConcurrencyToken();
        request.Property(r => r.ReviewCycle).HasColumnName("review_cycle").HasDefaultValue(1).IsConcurrencyToken();
        request.Property(r => r.SubmissionId).HasColumnName("submission_id");
        request.HasIndex(r => new { r.SubmittedBy, r.SubmissionId }).IsUnique().HasFilter("submission_id IS NOT NULL");
        request.HasKey(r => r.RequestId);
        request.Property(r => r.RequestId).HasColumnName("request_id");
        request.Property(r => r.EquipmentId).HasColumnName("equipment_id");
        request.Property(r => r.SubmittedBy).HasColumnName("submitted_by");
        request.HasOne<Equipment>().WithMany().HasForeignKey(r => r.EquipmentId).OnDelete(DeleteBehavior.Restrict);
        request.HasOne<User>().WithMany().HasForeignKey(r => r.SubmittedBy).OnDelete(DeleteBehavior.Restrict);
        request.Property(r => r.Description).HasColumnName("description").HasMaxLength(2000);
        request.Property(r => r.Status).HasColumnName("status").HasConversion<string>().IsConcurrencyToken();
        request.Property(r => r.SubmittedAt).HasColumnName("submitted_at")
            .HasConversion(value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
        request.HasIndex(r => new { r.SubmittedBy, r.RequestId });

        var activity = modelBuilder.Entity<ActivityLog>();
        activity.ToTable("ACTIVITY_LOG", table =>
        {
            // Exactly one target, matching the event family.
            table.HasCheckConstraint("CK_ACTIVITY_Target",
                "(event_type IN ('UserCreated', 'UserUpdated', 'RoleChanged', 'UserDeactivated', 'UserReactivated', 'PasswordReset', 'PasswordChanged')"
                + " AND target_user_id IS NOT NULL AND facility_id IS NULL AND equipment_id IS NULL AND request_id IS NULL)"
                + " OR (event_type = 'FacilityUpdated'"
                + " AND target_user_id IS NULL AND facility_id IS NOT NULL AND equipment_id IS NULL AND request_id IS NULL)"
                + " OR (event_type IN ('EquipmentRegistered', 'EquipmentUpdated')"
                + " AND target_user_id IS NULL AND facility_id IS NULL AND equipment_id IS NOT NULL AND request_id IS NULL)"
                + " OR (event_type IN ('RequestApproved', 'RequestRejected', 'RequestReopened')"
                + " AND target_user_id IS NULL AND facility_id IS NULL AND equipment_id IS NULL AND request_id IS NOT NULL)");
            table.HasCheckConstraint("CK_ACTIVITY_Cycle",
                "(request_id IS NULL AND review_cycle IS NULL) OR (request_id IS NOT NULL AND review_cycle IS NOT NULL"
                + " AND review_cycle > 0 AND (event_type <> 'RequestReopened' OR review_cycle > 1))");
            table.HasCheckConstraint("CK_ACTIVITY_Reason",
                "(event_type IN ('RequestRejected', 'RequestReopened') AND reason IS NOT NULL AND length(trim(reason)) BETWEEN 1 AND 2000)"
                + " OR (event_type NOT IN ('RequestRejected', 'RequestReopened') AND reason IS NULL)");
        });
        activity.HasKey(a => a.ActivityId);
        activity.Property(a => a.ActivityId).HasColumnName("activity_id");
        activity.Property(a => a.ActorId).HasColumnName("actor_id");
        activity.Property(a => a.OccurredAt).HasColumnName("occurred_at")
            .HasConversion(value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
        activity.Property(a => a.EventType).HasColumnName("event_type").HasConversion<string>();
        activity.Property(a => a.TargetUserId).HasColumnName("target_user_id");
        activity.Property(a => a.FacilityId).HasColumnName("facility_id");
        activity.Property(a => a.EquipmentId).HasColumnName("equipment_id");
        activity.Property(a => a.RequestId).HasColumnName("request_id");
        activity.Property(a => a.ReviewCycle).HasColumnName("review_cycle");
        activity.Property(a => a.Reason).HasColumnName("reason").HasMaxLength(2000);
        activity.HasOne<User>().WithMany().HasForeignKey(a => a.ActorId).OnDelete(DeleteBehavior.Restrict);
        activity.HasOne<User>().WithMany().HasForeignKey(a => a.TargetUserId).OnDelete(DeleteBehavior.Restrict);
        activity.HasOne<Facility>().WithMany().HasForeignKey(a => a.FacilityId).OnDelete(DeleteBehavior.Restrict);
        activity.HasOne<Equipment>().WithMany().HasForeignKey(a => a.EquipmentId).OnDelete(DeleteBehavior.Restrict);
        activity.HasOne<MaintenanceRequest>().WithMany().HasForeignKey(a => a.RequestId).OnDelete(DeleteBehavior.Restrict);
        activity.HasIndex(a => new { a.OccurredAt, a.ActivityId });
        activity.HasIndex(a => new { a.ActorId, a.OccurredAt });
        activity.HasIndex(a => new { a.TargetUserId, a.ActivityId });
        activity.HasIndex(a => new { a.FacilityId, a.ActivityId });
        activity.HasIndex(a => new { a.EquipmentId, a.ActivityId });
        activity.HasIndex(a => new { a.RequestId, a.ActivityId });
        activity.HasIndex(a => new { a.RequestId, a.ReviewCycle }, "UX_ACTIVITY_LOG_decision")
            .IsUnique().HasFilter("event_type IN ('RequestApproved', 'RequestRejected')");
        activity.HasIndex(a => new { a.RequestId, a.ReviewCycle }, "UX_ACTIVITY_LOG_reopening")
            .IsUnique().HasFilter("event_type = 'RequestReopened'");
        // EF rejects any attempt to update a saved event.
        foreach (var property in activity.Metadata.GetProperties())
            property.SetAfterSaveBehavior(PropertySaveBehavior.Throw);

        var user = modelBuilder.Entity<User>();
        user.ToTable("USERS", table =>
        {
            table.HasCheckConstraint("CK_USERS_PhoneNumber", "length(phone_number) <= 30");
            table.HasCheckConstraint("CK_USERS_Specialization", "length(specialization) <= 100");
            table.HasCheckConstraint("CK_USERS_Version", "version > 0");
            table.HasCheckConstraint("CK_USERS_Role", "role IN ('Administrator', 'Supervisor', 'Technician')");
            table.HasCheckConstraint("CK_USERS_Active", "is_active IN (0, 1)");
            table.HasCheckConstraint("CK_USERS_Name", "length(trim(full_name)) BETWEEN 1 AND 150");
            table.HasCheckConstraint("CK_USERS_Email", "length(email) BETWEEN 3 AND 254 AND email = lower(trim(email))");
            table.HasCheckConstraint("CK_USERS_Hash", "length(password_hash) > 0");
        });
        user.Property(u => u.PhoneNumber).HasColumnName("phone_number").HasMaxLength(30);
        user.Property(u => u.Specialization).HasColumnName("specialization").HasMaxLength(100);
        user.Property(u => u.CreatedAt).HasColumnName("created_at")
            .HasConversion<DateTime>(value => value!.Value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
        user.Property(u => u.LastLoginAt).HasColumnName("last_login_at")
            .HasConversion<DateTime>(value => value!.Value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
        user.Property(u => u.Version).HasColumnName("version").HasDefaultValue(1).IsConcurrencyToken();
        user.HasKey(u => u.UserId);
        user.Property(u => u.UserId).HasColumnName("user_id");
        user.Property(u => u.FullName).HasColumnName("full_name").HasMaxLength(150);
        user.Property(u => u.Email).HasColumnName("email").HasMaxLength(254);
        user.HasIndex(u => u.Email).IsUnique();
        user.Property(u => u.PasswordHash).HasColumnName("password_hash");
        user.Property(u => u.Role).HasColumnName("role").HasConversion<string>();
        user.Property(u => u.IsActive).HasColumnName("is_active");
    }
}
