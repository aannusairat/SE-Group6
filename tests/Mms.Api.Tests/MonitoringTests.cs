using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Mms.Api.Data;
using Mms.Api.Domain;
using Mms.Api.Dtos;
using Mms.Api.Services;
using Xunit;

namespace Mms.Api.Tests;

public sealed class MonitoringTests : MmsApiTest
{
    private const string Pump = """{ "assetTag": "EQP-000001", "sensorType": "Temperature", "unit": "°C", "thresholdValue": 80 }""";
    private const string PumpVibration = """{ "assetTag": "eqp-000001", "sensorType": "Vibration", "unit": "mm/s", "thresholdValue": 4.5 }""";
    private const string Boiler = """{ "assetTag": "EQP-000002", "sensorType": "Pressure", "unit": "bar", "thresholdValue": 12.5 }""";

    // Returns the listed values in order, then 0.5.
    private sealed class FixedRandom(params double[] values) : Random
    {
        private readonly Queue<double> queue = new(values);
        public override double NextDouble() => queue.TryDequeue(out var value) ? value : 0.5;
    }

    private async Task InScope(Func<IServiceProvider, Task> test)
    {
        await using var scope = host.Services.CreateAsyncScope();
        await test(scope.ServiceProvider);
    }

    private Task Db(Func<MmsDbContext, Task> test) => InScope(services => test(services.GetRequiredService<MmsDbContext>()));

    private async Task AddEquipment(params string[] names)
    {
        await Login(admin);
        foreach (var name in names)
            Assert.Equal(HttpStatusCode.OK, (await Write(admin, "equipment",
                new { name, status = "Operational", category = "Plant", location = "Amman" })).StatusCode);
    }

    private async Task<SensorSetupResult> Setup(params string[] definitions)
    {
        var file = Path.Combine(directory.FullName, Guid.NewGuid() + ".json");
        await File.WriteAllTextAsync(file, "[" + string.Join(",", definitions) + "]");
        SensorSetupResult? result = null;
        await InScope(async services => result = await services.GetRequiredService<SensorSetup>().RunAsync(file, default));
        return result!;
    }

    // A first value below 0.03 makes the next reading exceed its threshold.
    private Task Cycle(params double[] random) => InScope(services => new SensorWorker(services.GetRequiredService<MmsDbContext>(),
        clock, new FixedRandom(random), NullLogger<SensorWorker>.Instance).RunCycleAsync(default));

    private async Task<(int Sensors, int Readings, int Alerts)> Totals()
    {
        var totals = (0, 0, 0);
        await Db(async db => totals = (await db.Sensors.CountAsync(), await db.SensorReadings.CountAsync(), await db.Alerts.CountAsync()));
        return totals;
    }

    private static Task<PageResult<ReadingResponse>?> Readings(HttpClient client, string query = "") =>
        client.GetFromJsonAsync<PageResult<ReadingResponse>>("/api/monitoring" + query);

    // Unit
    [Theory]
    [InlineData("79.999", false)]
    [InlineData("80", false)]
    [InlineData("80.000", false)]
    [InlineData("80.001", true)]
    [InlineData("-5", false)]
    public void OnlyAValueAboveTheThresholdCreatesAnAlert(string text, bool exceeded)
    {
        var value = decimal.Parse(text, System.Globalization.CultureInfo.InvariantCulture);
        var time = DateTime.UtcNow;
        var sensor = Sensor.Register(1, " Temperature ", "°C", 80);
        var reading = sensor.RecordReading(value, time);
        Assert.Equal((value, time, exceeded), (reading.Value, reading.RecordedAt, reading.Alert is not null));
        if (exceeded)
            Assert.Equal(("Temperature 80.001 °C exceeded the threshold of 80 °C.", time), (reading.Alert!.Message, reading.Alert.GeneratedAt));
    }

    [Fact]
    public void InvalidSensorsAndReadingsAreRefused()
    {
        foreach (var threshold in new[] { 0m, -1m, 1.0001m, 1_000_000.001m })
            Assert.Throws<ArgumentOutOfRangeException>(() => Sensor.Register(1, "Temperature", "°C", threshold));
        Assert.Throws<ArgumentException>(() => Sensor.Register(1, "\u200b", "°C", 1));
        Assert.Throws<ArgumentException>(() => Sensor.Register(1, "Temperature", " ", 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => Sensor.Register(0, "Temperature", "°C", 1));
        var sensor = Sensor.Register(1, "Temperature", "°C", 80);
        Assert.Throws<ArgumentOutOfRangeException>(() => sensor.RecordReading(1.0001m, DateTime.UtcNow));
        Assert.Throws<ArgumentException>(() => sensor.RecordReading(1, DateTime.Now));
    }

    [Fact]
    public Task GeneratedValuesStayInTheDocumentedRange() => Db(db =>
    {
        var sensor = Sensor.Register(1, "Pressure", "bar", 10);
        decimal Value(params double[] random) =>
            new SensorWorker(db, clock, new FixedRandom(random), NullLogger<SensorWorker>.Instance).GenerateValue(sensor);
        Assert.Equal((6m, 9.5m), (Value(0.03, 0), Math.Round(Value(0.9, 0.99999), 1)));
        Assert.Equal((10.2m, 12m), (Value(0, 0), Math.Round(Value(0.0299, 0.99999), 1)));
        return Task.CompletedTask;
    });

    // Setup command
    [Fact]
    public async Task SetupCanRunAgainWithoutChangingSensorsOrReadings()
    {
        await AddEquipment("Pump", "Boiler");
        Assert.Equal((2, 0), await Counts(Pump, PumpVibration));
        await Cycle(0.01);
        List<string> before = [];
        await Db(async db => before = await Snapshot(db));

        // The same type in another case or with another threshold is still the same sensor.
        Assert.Equal((0, 2), await Counts(Pump.Replace("80", "20").Replace("Temperature", "TEMPERATURE"), PumpVibration));
        await Db(async db => Assert.Equal(before, await Snapshot(db)));

        // A later entry is added beside them.
        Assert.Equal((1, 2), await Counts(Pump, PumpVibration, Boiler));
        Assert.Equal((3, 2, 1), await Totals());

        async Task<(int, int)> Counts(params string[] definitions)
        {
            var result = await Setup(definitions);
            Assert.Empty(result.MissingTags);
            return (result.Registered, result.Skipped);
        }

        static async Task<List<string>> Snapshot(MmsDbContext db) =>
        [
            .. (await db.Sensors.AsNoTracking().OrderBy(s => s.SensorId).ToListAsync())
                .Select(s => $"{s.SensorId}|{s.EquipmentId}|{s.SensorType}|{s.Unit}|{s.ThresholdValue}|{s.IsActive}"),
            .. (await db.SensorReadings.AsNoTracking().Include(r => r.Alert).OrderBy(r => r.ReadingId).ToListAsync())
                .Select(r => $"{r.ReadingId}|{r.SensorId}|{r.Value}|{r.RecordedAt:O}|{r.Alert?.AlertId}|{r.Alert?.Message}")
        ];
    }

    [Fact]
    public async Task SetupReportsMissingEquipmentAndAddsItLater()
    {
        await AddEquipment("Pump");
        var first = await Setup(Pump, Boiler);
        Assert.Equal((1, 0, "EQP-000002"), (first.Registered, first.Skipped, Assert.Single(first.MissingTags)));
        await AddEquipment("Boiler");
        var second = await Setup(Pump, Boiler);
        Assert.Equal((1, 1, 0), (second.Registered, second.Skipped, second.MissingTags.Count));
    }

    [Theory]
    [InlineData("""{ "assetTag": "EQP-000001", "sensorType": "Pressure", "unit": "bar", "thresholdValue": 0 }""")]
    [InlineData("""{ "assetTag": "EQP-000001", "sensorType": "Pressure", "unit": "bar" }""")]
    [InlineData("""{ "assetTag": "EQP-000001", "sensorType": "Pressure", "unit": null, "thresholdValue": 5 }""")]
    [InlineData("""{ "assetTag": "EQP-000001", "sensorType": "Pressure", "unit": "bar", "thresholdValue": 5, "severity": "High" }""")]
    [InlineData("""{ "assetTag": "EQP-000001", "sensorType": "temperature", "unit": "°C", "thresholdValue": 5 }""")]
    [InlineData("""{ "assetTag": "EQP-000099", "sensorType": "Pressure", "unit": "bar", "thresholdValue": -5 }""")]
    [InlineData("null")]
    public async Task AnInvalidEntryRegistersNothing(string entry)
    {
        await AddEquipment("Pump");
        await Assert.ThrowsAnyAsync<Exception>(() => Setup(Pump, entry));
        Assert.Equal((0, 0, 0), await Totals());
    }

    [Fact]
    public async Task TwoSetupRunsAtOnceRegisterEachSensorOnce()
    {
        await AddEquipment("Pump", "Boiler");
        var results = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Task.Run(() => Setup(Pump, PumpVibration, Boiler))));
        Assert.Equal((3, 9), (results.Sum(r => r.Registered), results.Sum(r => r.Skipped)));
        Assert.Equal(3, (await Totals()).Sensors);
    }

    [Fact]
    public async Task ASetupRunChecksExistingSensorsOnlyAfterTheOtherWriterEnds()
    {
        await AddEquipment("Pump");
        var waiting = Task.FromResult(new SensorSetupResult(0, 0, []));
        await Db(async db =>
        {
            await using var writer = await db.Database.BeginTransactionAsync();
            waiting = Task.Run(() => Setup(Pump, PumpVibration));
            await Task.Delay(1000);
            Assert.False(waiting.IsCompleted);
            db.Sensors.Add(Sensor.Register(1, "Temperature", "°C", 80));
            await db.SaveChangesAsync();
            await writer.CommitAsync();
        });
        var result = await waiting;
        Assert.Equal((1, 1), (result.Registered, result.Skipped));
        Assert.Equal(2, (await Totals()).Sensors);
    }

    [Fact]
    public async Task ASetupErrorNamesTheEntry()
    {
        await AddEquipment("Pump");
        var invalid = await Assert.ThrowsAsync<ArgumentException>(() => Setup(PumpVibration, Pump.Replace("80", "0")));
        Assert.Contains("EQP-000001 Temperature", invalid.Message);
        var repeated = await Assert.ThrowsAsync<ArgumentException>(() => Setup(Pump, Pump));
        Assert.Contains("EQP-000001 lists Temperature", repeated.Message);
    }

    [Fact]
    public async Task TheReviewedConfigurationIsValid()
    {
        await AddEquipment("Pump");
        SensorSetupResult? result = null;
        await InScope(async services => result = await services.GetRequiredService<SensorSetup>()
            .RunAsync(services.GetRequiredService<IOptions<MonitoringOptions>>().Value.SensorFile, default));
        Assert.True(result!.Registered > 0);
        Assert.Equal(0, result.Skipped);
    }

    // Worker
    [Fact]
    public async Task ACycleStoresOneReadingPerActiveSensorAndLinksAlerts()
    {
        await AddEquipment("Pump", "Boiler");
        await Setup(Pump, PumpVibration, Boiler);
        await Db(db => db.Database.ExecuteSqlRawAsync("UPDATE SENSOR SET is_active = 0 WHERE sensor_id = 3"));
        await Cycle(0.01, 0); // Temperature 81.6 exceeds 80. Vibration stays within its threshold.
        await Db(async db =>
        {
            var readings = await db.SensorReadings.AsNoTracking().Include(r => r.Alert).OrderBy(r => r.SensorId).ToListAsync();
            Assert.Equal([1, 2], readings.Select(r => r.SensorId));
            Assert.All(readings, r => Assert.Equal((clock.Now.UtcDateTime, DateTimeKind.Utc), (r.RecordedAt, r.RecordedAt.Kind)));
            Assert.Equal((81.6m, readings[0].ReadingId), (readings[0].Value, readings[0].Alert!.ReadingId));
            Assert.Null(readings[1].Alert);
            // BR-11: an alert never creates a request.
            Assert.Equal(0, await db.MaintenanceRequests.CountAsync());
        });
    }

    [Fact]
    public async Task RepeatingASampleTimeStoresNothingTwice()
    {
        await AddEquipment("Pump", "Boiler");
        await Setup(Pump, Boiler);
        await Cycle(0.01);
        await Cycle(0.01);
        Assert.Equal((2, 2, 1), await Totals());
        clock.Now = clock.Now.AddMinutes(1);
        await Cycle();
        Assert.Equal((2, 4, 1), await Totals());
    }

    [Fact]
    public async Task AFailedAlertRollsBackItsReadingAndOtherSensorsContinue()
    {
        await AddEquipment("Pump", "Boiler");
        await Setup(Pump, Boiler);
        await Db(db => db.Database.ExecuteSqlRawAsync(
            "CREATE TRIGGER refuse BEFORE INSERT ON ALERT BEGIN SELECT RAISE(ABORT, 'refused'); END"));
        await Cycle(0.01, 0);
        await Db(async db => Assert.Equal(2, Assert.Single(await db.SensorReadings.AsNoTracking().ToListAsync()).SensorId));
        Assert.Equal((2, 1, 0), await Totals());
    }

    private sealed class FailOnce : SaveChangesInterceptor
    {
        public int Calls { get; private set; }
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData data, InterceptionResult<int> result,
            CancellationToken cancellationToken = default) =>
            ++Calls == 1 ? throw new DbUpdateException("Lost connection.") : new(result);
    }

    [Fact]
    public async Task ARetryStoresTheSameSampleOnce()
    {
        await AddEquipment("Pump");
        await Setup(Pump);
        var failure = new FailOnce();
        await Db(async original =>
        {
            await using var db = new MmsDbContext(new DbContextOptionsBuilder<MmsDbContext>()
                .UseSqlite(original.Database.GetConnectionString()).AddInterceptors(failure).Options);
            await new SensorWorker(db, clock, new FixedRandom(0.01, 0), NullLogger<SensorWorker>.Instance).RunCycleAsync(default);
        });
        Assert.Equal(2, failure.Calls);
        var item = Assert.Single((await Readings(admin))!.Items);
        Assert.Equal((81.6m, clock.Now.UtcDateTime, clock.Now.UtcDateTime), (item.Value, item.RecordedAt, item.Alert!.GeneratedAt));
        Assert.Equal((1, 1, 1), await Totals());
    }

    [Fact]
    public async Task TheDatabaseRefusesUnlinkedOrDuplicateRecords()
    {
        await AddEquipment("Pump");
        await Setup(Pump);
        await Cycle(0.01);
        await Db(async db =>
        {
            foreach (var (sql, rule) in new[]
            {
                ("INSERT INTO SENSOR (equipment_id, sensor_type, unit, threshold_value, is_active) VALUES (1, 'TEMPERATURE', 'C', '5.0', 1)", "UNIQUE"),
                ("INSERT INTO SENSOR (equipment_id, sensor_type, unit, threshold_value, is_active) VALUES (9, 'Noise', 'dB', '5.0', 1)", "FOREIGN KEY"),
                ("INSERT INTO SENSOR (equipment_id, sensor_type, unit, threshold_value, is_active) VALUES (1, 'Noise', 'dB', '0.0', 1)", "CK_SENSOR_Threshold"),
                ("INSERT INTO SENSOR_READING (sensor_id, value, recorded_at) SELECT sensor_id, '1.0', recorded_at FROM SENSOR_READING", "UNIQUE"),
                ("INSERT INTO SENSOR_READING (sensor_id, value, recorded_at) VALUES (9, '1.0', '2026-01-01')", "FOREIGN KEY"),
                ("INSERT INTO ALERT (reading_id, message, generated_at) VALUES (1, 'Again', '2026-01-01')", "UNIQUE"),
                ("INSERT INTO ALERT (reading_id, message, generated_at) VALUES (9, 'Lost', '2026-01-01')", "FOREIGN KEY"),
                ("DELETE FROM SENSOR_READING", "FOREIGN KEY"),
                ("DELETE FROM SENSOR", "FOREIGN KEY"),
                ("DELETE FROM EQUIPMENT", "FOREIGN KEY")
            })
                Assert.Contains(rule, (await Assert.ThrowsAsync<SqliteException>(() => db.Database.ExecuteSqlRawAsync(sql))).Message);
        });
    }

    // Scheduler
    private InternalScheduler Scheduler(int seconds, ILogger<InternalScheduler>? logger = null) => new(host.Services.GetRequiredService<IServiceScopeFactory>(),
        Options.Create(new MonitoringOptions { IntervalSeconds = seconds }), TimeProvider.System, logger ?? NullLogger<InternalScheduler>.Instance);

    private sealed class ErrorCount : ILogger<InternalScheduler>
    {
        public int Value;
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel level) => true;
        public void Log<TState>(LogLevel level, EventId id, TState state, Exception? error, Func<TState, Exception?, string> format)
        {
            if (level == LogLevel.Error)
                Interlocked.Increment(ref Value);
        }
    }

    // Moves the sample clock until the scheduler has stored at least this many readings.
    private async Task WaitForReadings(int count)
    {
        for (var attempt = 0; attempt < 100 && (await Totals()).Readings < count; attempt++)
        {
            clock.Now = clock.Now.AddSeconds(1);
            await Task.Delay(100);
        }
        Assert.True((await Totals()).Readings >= count);
    }

    [Fact]
    public async Task TheSchedulerSurvivesAFailedCycleAndStopsCleanly()
    {
        await AddEquipment("Pump");
        await Setup(Pump);
        var errors = new ErrorCount();
        using var scheduler = Scheduler(1, errors);
        await scheduler.StartAsync(default);
        await WaitForReadings(1);
        Assert.Equal(0, errors.Value);

        await Db(db => db.Database.ExecuteSqlRawAsync("ALTER TABLE SENSOR RENAME TO SENSOR_AWAY"));
        for (var attempt = 0; attempt < 100 && errors.Value == 0; attempt++)
            await Task.Delay(100);
        Assert.True(errors.Value > 0);
        Assert.False(scheduler.ExecuteTask!.IsCompleted);
        await Db(db => db.Database.ExecuteSqlRawAsync("ALTER TABLE SENSOR_AWAY RENAME TO SENSOR"));
        await WaitForReadings((await Totals()).Readings + 1);

        await scheduler.StopAsync(default);
        Assert.True(scheduler.ExecuteTask!.IsCompletedSuccessfully);
        var stopped = await Totals();
        clock.Now = clock.Now.AddMinutes(1);
        await Task.Delay(1300);
        Assert.Equal(stopped, await Totals());
    }

    [Fact]
    public async Task StoppingDuringADatabaseLockIsANormalShutdown()
    {
        await AddEquipment("Pump");
        await Setup(Pump);
        using var scheduler = Scheduler(1);
        await Db(async db =>
        {
            // This writer blocks the cycle until its busy timeout ends.
            await using var writer = await db.Database.BeginTransactionAsync();
            await scheduler.StartAsync(default);
            await Task.Delay(2000);
            await scheduler.StopAsync(default);
        });
        Assert.True(scheduler.ExecuteTask!.IsCompletedSuccessfully, scheduler.ExecuteTask.Exception?.ToString());
        Assert.Equal((1, 0, 0), await Totals());
    }

    [Fact]
    public async Task AnIntervalOfZeroTurnsTheSimulationOff()
    {
        using var scheduler = Scheduler(0);
        await scheduler.StartAsync(default);
        await scheduler.ExecuteTask!.WaitAsync(TimeSpan.FromSeconds(5));
        // The application registers the same scheduler as a hosted service.
        Assert.Single(host.Services.GetServices<IHostedService>().OfType<InternalScheduler>());
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("86401")]
    public async Task AnInvalidIntervalStopsTheStart(string seconds)
    {
        await using var invalid = host.WithWebHostBuilder(builder => builder.UseSetting("Monitoring:IntervalSeconds", seconds));
        Assert.Throws<OptionsValidationException>(() => invalid.CreateClient());
    }

    // API
    [Fact]
    public async Task AuthorizedUsersReadLinkedReadingsAndAlerts()
    {
        await AddEquipment("Pump", "Boiler");
        await Setup(Pump, PumpVibration, Boiler);
        await Cycle(0.01, 0);
        var firstCycle = clock.Now.UtcDateTime;
        clock.Now = clock.Now.AddMinutes(1);
        await Cycle();
        using var supervisor = await Staff("supervisor@example.invalid", "Supervisor");

        foreach (var client in new[] { admin, supervisor })
        {
            var all = (await Readings(client))!;
            Assert.Equal([6, 5, 4, 3, 2, 1], all.Items.Select(r => r.ReadingId));
            var alerts = (await Readings(client, "?status=Exceeded"))!;
            var item = Assert.Single(alerts.Items);
            Assert.Equal((1, 1, "EQP-000001", "Pump", "Temperature", "°C", 80m, 81.6m, firstCycle), (item.ReadingId, item.EquipmentId,
                item.AssetTag, item.EquipmentName, item.SensorType, item.Unit, item.ThresholdValue, item.Value, item.RecordedAt));
            Assert.Equal((1, "Temperature 81.6 °C exceeded the threshold of 80 °C.", firstCycle),
                (item.Alert!.AlertId, item.Alert.Message, item.Alert.GeneratedAt));
            Assert.Equal(5, (await Readings(client, "?status=WithinThreshold"))!.TotalCount);
            Assert.Equal(new ReadingCounts(6, 1, 5), await client.GetFromJsonAsync<ReadingCounts>("/api/monitoring/summary"));
        }

        var second = (await Readings(admin, "?page=2&pageSize=4"))!;
        Assert.Equal((2, false, 6), (second.Items.Count, second.HasNext, second.TotalCount));
        Assert.Equal(2, (await Readings(admin, "?search=boiler"))!.TotalCount);
        Assert.Equal(4, (await Readings(admin, "?search=eqp-000001"))!.TotalCount);
        Assert.Equal(2, (await Readings(admin, "?search=VIBR"))!.TotalCount);
        Assert.Equal(0, (await Readings(admin, "?search=%25"))!.TotalCount);
    }

    [Fact]
    public async Task EquipmentSensorsShowTheirLatestReading()
    {
        await AddEquipment("Pump", "Boiler", "Bare");
        await Setup(Pump, PumpVibration, Boiler);
        async Task<List<SensorResponse>> Sensors(int id) => (await admin.GetFromJsonAsync<List<SensorResponse>>($"/api/monitoring/equipment/{id}"))!;

        Assert.All(await Sensors(1), s => Assert.Equal((null, null, null), (s.LatestValue, s.LatestRecordedAt, s.LatestExceeded)));
        await Cycle();
        clock.Now = clock.Now.AddMinutes(1);
        await Cycle(0.01, 0);
        var sensors = await Sensors(1);
        Assert.Equal(["Temperature", "Vibration"], sensors.Select(s => s.SensorType));
        Assert.Equal((81.6m, clock.Now.UtcDateTime, true), (sensors[0].LatestValue, sensors[0].LatestRecordedAt, sensors[0].LatestExceeded));
        Assert.False(sensors[1].LatestExceeded);
        Assert.Empty(await Sensors(3));
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/api/monitoring/equipment/99")).StatusCode);
    }

    [Fact]
    public async Task TheLatestReadingIsTheSameEverywhereAfterTheClockMovesBack()
    {
        await AddEquipment("Pump");
        await Setup(Pump);
        await Cycle();
        clock.Now = clock.Now.AddMinutes(-5);
        await Cycle(0.01, 0);

        var listed = (await Readings(admin))!.Items[0];
        var sensor = Assert.Single((await admin.GetFromJsonAsync<List<SensorResponse>>("/api/monitoring/equipment/1"))!);
        Assert.Equal((2, 81.6m, clock.Now.UtcDateTime), (listed.ReadingId, listed.Value, listed.RecordedAt));
        Assert.Equal((listed.Value, listed.RecordedAt, true), (sensor.LatestValue, sensor.LatestRecordedAt, sensor.LatestExceeded));
    }

    [Fact]
    public async Task OtherUsersAndWritesAreRefused()
    {
        await AddEquipment("Pump");
        await Setup(Pump);
        await Cycle(0.01);
        using var technician = await Staff(StaffEmail, "Technician");
        using var visitor = Client();
        foreach (var path in new[] { "monitoring", "monitoring/summary", "monitoring/equipment/1" })
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await technician.GetAsync("/api/" + path)).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync("/api/" + path)).StatusCode);
            foreach (var method in new[] { HttpMethod.Post, HttpMethod.Put, HttpMethod.Delete })
                Assert.Equal(HttpStatusCode.MethodNotAllowed, (await Write(admin, path, new { }, method)).StatusCode);
        }
        foreach (var query in new[] { "?page=0", "?pageSize=101", "?status=High", "?search=" + new string('a', 201) })
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync("/api/monitoring" + query)).StatusCode);
        Assert.Equal((1, 1, 1), await Totals());

        // A deactivated administrator loses access at once.
        using var second = await Staff("second@example.invalid", "Administrator");
        Assert.Equal(HttpStatusCode.OK, (await second.GetAsync("/api/monitoring")).StatusCode);
        await Db(db => db.Database.ExecuteSqlRawAsync("UPDATE USERS SET is_active = 0 WHERE email = 'second@example.invalid'"));
        Assert.Equal(HttpStatusCode.Unauthorized, (await second.GetAsync("/api/monitoring")).StatusCode);
    }

    // Component: the service checks the live role without the controller.
    [Theory]
    [InlineData("Technician", false)]
    [InlineData("Supervisor", true)]
    [InlineData("Administrator", true)]
    public async Task TheServiceChecksTheRoleItself(string role, bool allowed)
    {
        await AddEquipment("Pump");
        using var client = await Staff(StaffEmail, role);
        await InScope(async services =>
        {
            var actor = await services.GetRequiredService<AuthService>().LoginAsync(StaffEmail, password, new ClaimsPrincipal(), default);
            var monitoring = services.GetRequiredService<MonitoringService>();
            Assert.Equal(allowed, await monitoring.ListReadingsAsync(actor!, new ReadingQuery(), default) is not null);
            Assert.Equal(allowed, await monitoring.CountReadingsAsync(actor!, default) is not null);
            Assert.Equal(allowed, await monitoring.ListEquipmentSensorsAsync(actor!, 1, default) is not null);
        });
    }

    // Migration
    [Fact]
    public async Task UpgradeOfAPopulatedDatabaseKeepsEveryRecord()
    {
        await AddEquipment("Pump");
        using var technician = await Staff(StaffEmail, "Technician");
        await Write(technician, "requests", new { submissionId = Guid.NewGuid(), equipmentId = 1, description = "تسرب Leak" });
        await Write(admin, "spare-parts", new { name = "Bearing", unitPrice = 2.125m, stockQuantity = 5 });
        await Db(async db =>
        {
            const string rows = """
                SELECT (SELECT group_concat(equipment_id || asset_tag || name || registered_at) FROM EQUIPMENT)
                    || (SELECT group_concat(request_id || description || submitted_at || status) FROM MAINTENANCE_REQUEST)
                    || (SELECT group_concat(name || unit_price || stock_quantity || version) FROM SPARE_PART)
                    || (SELECT group_concat(activity_id || event_type || occurred_at) FROM ACTIVITY_LOG)
                    || (SELECT group_concat(user_id || email || password_hash) FROM USERS) AS Value
                """;
            Task<string> Text(string sql) => db.Database.SqlQueryRaw<string>(sql).SingleAsync();
            await db.Database.MigrateAsync("AddSparePartsCosts");
            var before = await Text(rows);
            Assert.Equal(new[] { "20261231110240_AddMonitoring", "20261231140202_AddScheduledTask" }, await db.Database.GetPendingMigrationsAsync());
            await db.Database.MigrateAsync();
            Assert.Equal(before, await Text(rows));
            Assert.Equal("ok", await Text("SELECT integrity_check AS Value FROM pragma_integrity_check"));
            Assert.Equal("0", await Text("SELECT CAST(count(*) AS TEXT) AS Value FROM pragma_foreign_key_check"));
            Assert.False(db.Database.HasPendingModelChanges());
        });
        Assert.Equal((1, 0), ((await Setup(Pump)).Registered, (await Totals()).Readings));
    }

    [Fact]
    public async Task DowngradeRefusesToDiscardSensorData()
    {
        await AddEquipment("Pump");
        await Setup(Pump);
        await Cycle(0.01);
        await Db(async db =>
        {
            var error = await Assert.ThrowsAsync<SqliteException>(() => db.Database.MigrateAsync("AddSparePartsCosts"));
            Assert.Contains("CK_SensorDataWouldBeLost", error.Message);
            // The later step had nothing to lose and was undone first.
            Assert.EndsWith("AddScheduledTask", Assert.Single(await db.Database.GetPendingMigrationsAsync()));
        });
        Assert.Equal((1, 1, 1), await Totals());
    }
}
