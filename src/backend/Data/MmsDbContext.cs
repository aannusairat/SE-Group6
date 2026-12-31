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
    public DbSet<PreventiveMaintenanceSchedule> Schedules => Set<PreventiveMaintenanceSchedule>();
    public DbSet<WorkOrder> WorkOrders => Set<WorkOrder>();
    public DbSet<MaintenanceRecord> MaintenanceRecords => Set<MaintenanceRecord>();
    public DbSet<SparePart> SpareParts => Set<SparePart>();
    public DbSet<WorkOrderSparePart> WorkOrderSpareParts => Set<WorkOrderSparePart>();
    public DbSet<Sensor> Sensors => Set<Sensor>();
    public DbSet<SensorReading> SensorReadings => Set<SensorReading>();
    public DbSet<Alert> Alerts => Set<Alert>();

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

        var schedule = modelBuilder.Entity<PreventiveMaintenanceSchedule>();
        schedule.ToTable("PREVENTIVE_SCHEDULE", table =>
        {
            table.HasCheckConstraint("CK_SCHEDULE_Task", "length(trim(task)) BETWEEN 1 AND 2000");
            table.HasCheckConstraint("CK_SCHEDULE_Interval", "interval_days > 0");
            table.HasCheckConstraint("CK_SCHEDULE_Active", "is_active IN (0, 1)");
            table.HasCheckConstraint("CK_SCHEDULE_Version", "version > 0");
        });
        schedule.HasKey(s => s.ScheduleId);
        schedule.Property(s => s.ScheduleId).HasColumnName("schedule_id");
        schedule.Property(s => s.EquipmentId).HasColumnName("equipment_id");
        schedule.Property(s => s.Task).HasColumnName("task").HasMaxLength(2000);
        schedule.Property(s => s.IntervalDays).HasColumnName("interval_days");
        schedule.Property(s => s.NextDueDate).HasColumnName("next_due_date");
        schedule.Property(s => s.IsActive).HasColumnName("is_active");
        schedule.Property(s => s.Version).HasColumnName("version").HasDefaultValue(1).IsConcurrencyToken();
        schedule.HasOne<Equipment>().WithMany().HasForeignKey(s => s.EquipmentId).OnDelete(DeleteBehavior.Restrict);

        var order = modelBuilder.Entity<WorkOrder>();
        order.ToTable("WORK_ORDER", table =>
        {
            // Exactly one source. Only a preventive order has a due date (BR-04).
            table.HasCheckConstraint("CK_ORDER_Source",
                "(request_id IS NOT NULL AND schedule_id IS NULL AND scheduled_due_date IS NULL)"
                + " OR (request_id IS NULL AND schedule_id IS NOT NULL AND scheduled_due_date IS NOT NULL)");
            // Older preventive orders may have no saved task, so its absence is allowed.
            table.HasCheckConstraint("CK_ORDER_ScheduledTask",
                "scheduled_task IS NULL OR (schedule_id IS NOT NULL AND length(trim(scheduled_task)) BETWEEN 1 AND 2000)");
            table.HasCheckConstraint("CK_ORDER_Priority", "priority IN ('Low', 'Medium', 'High')");
            // Each status needs the times of every step before it and none of the later ones (BR-06, BR-09).
            table.HasCheckConstraint("CK_ORDER_State",
                "(status = 'Assigned' AND started_at IS NULL AND completed_at IS NULL AND maintenance_description IS NULL"
                + " AND reviewed_at IS NULL AND reviewed_by IS NULL)"
                + " OR (status = 'InProgress' AND started_at IS NOT NULL AND completed_at IS NULL AND maintenance_description IS NULL"
                + " AND reviewed_at IS NULL AND reviewed_by IS NULL)"
                + " OR (status = 'Completed' AND started_at IS NOT NULL AND completed_at IS NOT NULL AND maintenance_description IS NOT NULL"
                + " AND reviewed_at IS NULL AND reviewed_by IS NULL)"
                + " OR (status = 'Reviewed' AND started_at IS NOT NULL AND completed_at IS NOT NULL AND maintenance_description IS NOT NULL"
                + " AND reviewed_at IS NOT NULL AND reviewed_by IS NOT NULL)");
            // A missing time makes its comparison NULL, which SQLite accepts.
            table.HasCheckConstraint("CK_ORDER_Times",
                "started_at >= created_at AND completed_at >= started_at AND reviewed_at >= completed_at");
            table.HasCheckConstraint("CK_ORDER_Description", "length(trim(maintenance_description)) BETWEEN 1 AND 2000");
            // EF stores decimals as text, so compare the number.
            table.HasCheckConstraint("CK_ORDER_Cost", "CAST(other_cost AS REAL) >= 0");
            table.HasCheckConstraint("CK_ORDER_Version", "version > 0");
        });
        order.HasKey(o => o.WorkOrderId);
        order.Property(o => o.WorkOrderId).HasColumnName("work_order_id");
        order.Property(o => o.RequestId).HasColumnName("request_id");
        order.Property(o => o.ScheduleId).HasColumnName("schedule_id");
        order.Property(o => o.ScheduledDueDate).HasColumnName("scheduled_due_date");
        // EF rejects any later change, so the order keeps the task it was created with (D18).
        order.Property(o => o.ScheduledTask).HasColumnName("scheduled_task").HasMaxLength(2000)
            .Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Throw);
        order.Property(o => o.CreatedBy).HasColumnName("created_by");
        order.Property(o => o.AssignedTo).HasColumnName("assigned_to");
        order.Property(o => o.ReviewedBy).HasColumnName("reviewed_by");
        order.Property(o => o.Priority).HasColumnName("priority").HasConversion<string>();
        order.Property(o => o.Status).HasColumnName("status").HasConversion<string>().IsConcurrencyToken();
        order.Property(o => o.CreatedAt).HasColumnName("created_at")
            .HasConversion(value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
        order.Property(o => o.StartedAt).HasColumnName("started_at")
            .HasConversion<DateTime>(value => value!.Value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
        order.Property(o => o.CompletedAt).HasColumnName("completed_at")
            .HasConversion<DateTime>(value => value!.Value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
        order.Property(o => o.ReviewedAt).HasColumnName("reviewed_at")
            .HasConversion<DateTime>(value => value!.Value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
        order.Property(o => o.MaintenanceDescription).HasColumnName("maintenance_description").HasMaxLength(2000);
        order.Property(o => o.OtherCost).HasColumnName("other_cost").HasPrecision(12, 3).HasDefaultValue(0m);
        order.Property(o => o.Version).HasColumnName("version").HasDefaultValue(1).IsConcurrencyToken();
        order.HasOne<MaintenanceRequest>().WithMany().HasForeignKey(o => o.RequestId).OnDelete(DeleteBehavior.Restrict);
        order.HasOne<PreventiveMaintenanceSchedule>().WithMany().HasForeignKey(o => o.ScheduleId).OnDelete(DeleteBehavior.Restrict);
        order.HasOne<User>().WithMany().HasForeignKey(o => o.CreatedBy).OnDelete(DeleteBehavior.Restrict);
        order.HasOne<User>().WithMany().HasForeignKey(o => o.AssignedTo).OnDelete(DeleteBehavior.Restrict);
        order.HasOne<User>().WithMany().HasForeignKey(o => o.ReviewedBy).OnDelete(DeleteBehavior.Restrict);
        order.HasIndex(o => o.RequestId).IsUnique().HasFilter("request_id IS NOT NULL");
        order.HasIndex(o => new { o.ScheduleId, o.ScheduledDueDate }).IsUnique().HasFilter("schedule_id IS NOT NULL");
        order.HasIndex(o => new { o.AssignedTo, o.WorkOrderId });

        var record = modelBuilder.Entity<MaintenanceRecord>();
        record.ToTable("MAINTENANCE_RECORD", table => table.HasCheckConstraint("CK_RECORD_Downtime",
            "(downtime_start IS NULL AND downtime_end IS NULL)"
            + " OR (downtime_start IS NOT NULL AND downtime_end IS NOT NULL AND downtime_end >= downtime_start)"));
        record.HasKey(r => r.WorkOrderId);
        record.Property(r => r.WorkOrderId).HasColumnName("work_order_id").ValueGeneratedNever();
        record.Property(r => r.DowntimeStart).HasColumnName("downtime_start")
            .HasConversion<DateTime>(value => value!.Value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
        record.Property(r => r.DowntimeEnd).HasColumnName("downtime_end")
            .HasConversion<DateTime>(value => value!.Value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
        record.HasOne<WorkOrder>().WithOne().HasForeignKey<MaintenanceRecord>(r => r.WorkOrderId).OnDelete(DeleteBehavior.Restrict);

        var part = modelBuilder.Entity<SparePart>();
        part.ToTable("SPARE_PART", table =>
        {
            table.HasCheckConstraint("CK_PART_Name", "length(trim(name)) BETWEEN 1 AND 150");
            table.HasCheckConstraint("CK_PART_Description", "length(description) <= 2000");
            table.HasCheckConstraint("CK_PART_Price", "CAST(unit_price AS REAL) BETWEEN 0 AND 999999999.999");
            table.HasCheckConstraint("CK_PART_Stock", "stock_quantity >= 0");
            table.HasCheckConstraint("CK_PART_Version", "version > 0");
        });
        part.HasKey(p => p.SparePartId);
        part.Property(p => p.SparePartId).HasColumnName("spare_part_id");
        part.Property(p => p.Version).HasColumnName("version").HasDefaultValue(1).IsConcurrencyToken();
        part.Property(p => p.Name).HasColumnName("name").HasMaxLength(150);
        part.Property(p => p.Description).HasColumnName("description").HasMaxLength(2000);
        part.Property(p => p.UnitPrice).HasColumnName("unit_price").HasPrecision(12, 3);
        part.Property(p => p.StockQuantity).HasColumnName("stock_quantity");
        part.HasIndex(p => new { p.Name, p.SparePartId });

        var usedPart = modelBuilder.Entity<WorkOrderSparePart>();
        usedPart.ToTable("WORK_ORDER_SPARE_PART", table =>
        {
            table.HasCheckConstraint("CK_ORDER_PART_Quantity", "quantity > 0");
            table.HasCheckConstraint("CK_ORDER_PART_Price", "CAST(unit_price AS REAL) BETWEEN 0 AND 999999999.999");
        });
        usedPart.HasKey(p => new { p.WorkOrderId, p.SparePartId });
        usedPart.Property(p => p.WorkOrderId).HasColumnName("work_order_id");
        usedPart.Property(p => p.SparePartId).HasColumnName("spare_part_id");
        usedPart.Property(p => p.Quantity).HasColumnName("quantity");
        usedPart.Property(p => p.UnitPrice).HasColumnName("unit_price").HasPrecision(12, 3);
        usedPart.HasOne<WorkOrder>().WithMany().HasForeignKey(p => p.WorkOrderId).OnDelete(DeleteBehavior.Restrict);
        usedPart.HasOne<SparePart>().WithMany().HasForeignKey(p => p.SparePartId).OnDelete(DeleteBehavior.Restrict);

        var sensor = modelBuilder.Entity<Sensor>();
        sensor.ToTable("SENSOR", table =>
        {
            table.HasCheckConstraint("CK_SENSOR_Type", "length(trim(sensor_type)) BETWEEN 1 AND 50");
            table.HasCheckConstraint("CK_SENSOR_Unit", "length(trim(unit)) BETWEEN 1 AND 20");
            table.HasCheckConstraint("CK_SENSOR_Threshold", "CAST(threshold_value AS REAL) > 0 AND CAST(threshold_value AS REAL) <= 1000000");
            table.HasCheckConstraint("CK_SENSOR_Active", "is_active IN (0, 1)");
        });
        sensor.HasKey(s => s.SensorId);
        sensor.Property(s => s.SensorId).HasColumnName("sensor_id");
        sensor.Property(s => s.EquipmentId).HasColumnName("equipment_id");
        sensor.Property(s => s.SensorType).HasColumnName("sensor_type").HasMaxLength(Sensor.MaximumTypeLength).UseCollation("NOCASE");
        sensor.Property(s => s.Unit).HasColumnName("unit").HasMaxLength(Sensor.MaximumUnitLength);
        sensor.Property(s => s.ThresholdValue).HasColumnName("threshold_value").HasPrecision(12, 3);
        sensor.Property(s => s.IsActive).HasColumnName("is_active");
        sensor.HasOne<Equipment>().WithMany().HasForeignKey(s => s.EquipmentId).OnDelete(DeleteBehavior.Restrict);
        // One sensor of each type per equipment (D16).
        sensor.HasIndex(s => new { s.EquipmentId, s.SensorType }).IsUnique();

        var reading = modelBuilder.Entity<SensorReading>();
        reading.ToTable("SENSOR_READING", table =>
            table.HasCheckConstraint("CK_READING_Value", "CAST(value AS REAL) BETWEEN -999999999.999 AND 999999999.999"));
        reading.HasKey(r => r.ReadingId);
        reading.Property(r => r.ReadingId).HasColumnName("reading_id");
        reading.Property(r => r.SensorId).HasColumnName("sensor_id");
        reading.Property(r => r.Value).HasColumnName("value").HasPrecision(12, 3);
        reading.Property(r => r.RecordedAt).HasColumnName("recorded_at")
            .HasConversion(value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
        reading.HasOne<Sensor>().WithMany().HasForeignKey(r => r.SensorId).OnDelete(DeleteBehavior.Restrict);
        // A retry with the same sample time cannot store a second reading.
        reading.HasIndex(r => new { r.SensorId, r.RecordedAt }).IsUnique();

        var alert = modelBuilder.Entity<Alert>();
        alert.ToTable("ALERT", table =>
            table.HasCheckConstraint("CK_ALERT_Message", "length(trim(message)) BETWEEN 1 AND 500"));
        alert.HasKey(a => a.AlertId);
        alert.Property(a => a.AlertId).HasColumnName("alert_id");
        alert.Property(a => a.ReadingId).HasColumnName("reading_id");
        alert.Property(a => a.Message).HasColumnName("message").HasMaxLength(Alert.MaximumMessageLength);
        alert.Property(a => a.GeneratedAt).HasColumnName("generated_at")
            .HasConversion(value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
        reading.HasOne(r => r.Alert).WithOne().HasForeignKey<Alert>(a => a.ReadingId).OnDelete(DeleteBehavior.Restrict);

        var activity = modelBuilder.Entity<ActivityLog>();
        activity.ToTable("ACTIVITY_LOG", table =>
        {
            // Exactly one target, matching the event family.
            table.HasCheckConstraint("CK_ACTIVITY_Target",
                "(event_type IN ('UserCreated', 'UserUpdated', 'RoleChanged', 'UserDeactivated', 'UserReactivated', 'PasswordReset', 'PasswordChanged')"
                + " AND target_user_id IS NOT NULL AND facility_id IS NULL AND equipment_id IS NULL AND request_id IS NULL AND work_order_id IS NULL)"
                + " OR (event_type = 'FacilityUpdated'"
                + " AND target_user_id IS NULL AND facility_id IS NOT NULL AND equipment_id IS NULL AND request_id IS NULL AND work_order_id IS NULL)"
                + " OR (event_type IN ('EquipmentRegistered', 'EquipmentUpdated')"
                + " AND target_user_id IS NULL AND facility_id IS NULL AND equipment_id IS NOT NULL AND request_id IS NULL AND work_order_id IS NULL)"
                + " OR (event_type IN ('RequestApproved', 'RequestRejected', 'RequestReopened')"
                + " AND target_user_id IS NULL AND facility_id IS NULL AND equipment_id IS NULL AND request_id IS NOT NULL AND work_order_id IS NULL)"
                + " OR (event_type = 'WorkOrderReassigned'"
                + " AND target_user_id IS NULL AND facility_id IS NULL AND equipment_id IS NULL AND request_id IS NULL AND work_order_id IS NOT NULL)");
            table.HasCheckConstraint("CK_ACTIVITY_Cycle",
                "(request_id IS NULL AND review_cycle IS NULL) OR (request_id IS NOT NULL AND review_cycle IS NOT NULL"
                + " AND review_cycle > 0 AND (event_type <> 'RequestReopened' OR review_cycle > 1))");
            table.HasCheckConstraint("CK_ACTIVITY_Reason",
                "(event_type IN ('RequestRejected', 'RequestReopened', 'WorkOrderReassigned') AND reason IS NOT NULL AND length(trim(reason)) BETWEEN 1 AND 2000)"
                + " OR (event_type NOT IN ('RequestRejected', 'RequestReopened', 'WorkOrderReassigned') AND reason IS NULL)");
            table.HasCheckConstraint("CK_ACTIVITY_Assignees",
                "(event_type = 'WorkOrderReassigned' AND previous_assignee_id IS NOT NULL AND new_assignee_id IS NOT NULL"
                + " AND previous_assignee_id <> new_assignee_id)"
                + " OR (event_type <> 'WorkOrderReassigned' AND previous_assignee_id IS NULL AND new_assignee_id IS NULL)");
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
        activity.Property(a => a.WorkOrderId).HasColumnName("work_order_id");
        activity.Property(a => a.PreviousAssigneeId).HasColumnName("previous_assignee_id");
        activity.Property(a => a.NewAssigneeId).HasColumnName("new_assignee_id");
        activity.HasOne<WorkOrder>().WithMany().HasForeignKey(a => a.WorkOrderId).OnDelete(DeleteBehavior.Restrict);
        activity.HasOne<User>().WithMany().HasForeignKey(a => a.PreviousAssigneeId).OnDelete(DeleteBehavior.Restrict);
        activity.HasOne<User>().WithMany().HasForeignKey(a => a.NewAssigneeId).OnDelete(DeleteBehavior.Restrict);
        activity.HasIndex(a => new { a.WorkOrderId, a.ActivityId });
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
