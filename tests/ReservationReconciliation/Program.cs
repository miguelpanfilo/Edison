using System.Diagnostics;
using Edison.Common.Models;
using Edison.Common.Protocol;
using Edison.Server.Persistence;
using Edison.Server.Services;

// Run against a disposable database initialized with schema.sql.
string connection = Environment.GetEnvironmentVariable("EDISON_TEST_DB")
    ?? throw new InvalidOperationException("Set EDISON_TEST_DB to a disposable MySQL database initialized with schema.sql.");
var db = new DatabaseConnection(connection);
var vehicles = new VehicleRepository(db);
var reservations = new ReservationRepository(db);
string model = "reconciliation-" + Guid.NewGuid().ToString("N");
string folder = Path.Combine(Path.GetTempPath(), model);
var receipts = new ReceiptService(folder);
var pendingService = new ReservationService(vehicles, reservations, 60, receipts);
var immediateService = new ReservationService(vehicles, reservations, 0, receipts);
void Check(bool value, string message)
{
    if (!value) throw new Exception(message);
    Console.WriteLine("PASS: " + message);
}
string Receipt(Guid id) => Path.Combine(folder, $"comprobante-{id}.txt");
try
{
    await vehicles.TryAddAsync(new VehicleDto
    {
        ModelName = model, Description = "Integration test", Price = 1,
        PromisedDeliveryDate = DateTime.Today.AddDays(1), Stock = 100, CreatorUsername = "test"
    });
    var pending = await pendingService.RequestReservationAsync(model, "alice");
    Check(pending.Status == StatusCode.Ok, "request persisted");
    Check(await pendingService.CancelReservationAsync(pending.ReservationId, "bob") == StatusCode.NotFound,
        "another user cannot cancel");
    Check(await pendingService.CancelReservationAsync(pending.ReservationId, "alice") == StatusCode.Ok,
        "pending reservation cancelled");
    Check(await pendingService.CancelReservationAsync(pending.ReservationId, "alice") == StatusCode.OperationNotAllowed,
        "duplicate cancellation rejected");
    Check((await vehicles.GetByNameAsync(model))!.ReservedUnits == 0, "stock returned exactly once");
    Check(!await reservations.TryResolveAsync(pending.ReservationId, ReservationState.Confirmed, DateTime.Now),
        "late confirmation cannot overwrite cancellation");
    Check(!File.Exists(Receipt(pending.ReservationId)), "cancelled pending reservation has no receipt");

    var confirmed = await immediateService.RequestReservationAsync(model, "alice");
    var timeout = Stopwatch.StartNew();
    while (!File.Exists(Receipt(confirmed.ReservationId)) && timeout.Elapsed < TimeSpan.FromSeconds(10))
        await Task.Delay(20);
    await immediateService.StopAsync();
    Check((await reservations.GetByIdAsync(confirmed.ReservationId))!.State == ReservationState.Confirmed,
        "reservation confirmed in MySQL");
    string content = await File.ReadAllTextAsync(Receipt(confirmed.ReservationId));
    Check(content.Contains("alice") && content.Contains(model) && content.Contains(confirmed.ReservationId.ToString()),
        "receipt contains persisted reservation details");
    Check(await immediateService.CancelReservationAsync(confirmed.ReservationId, "alice") == StatusCode.Ok,
        "confirmed reservation can be cancelled");
    Check(File.Exists(Receipt(confirmed.ReservationId)), "confirmation receipt retained after cancellation");

    for (int i = 0; i < 50; i++)
    {
        var reservation = new ReservationDto
        {
            Id = Guid.NewGuid(), VehicleModelName = model, RequestingUsername = "alice",
            CreationDate = DateTime.Now, LastUpdateDate = DateTime.Now, State = ReservationState.Pending
        };
        await reservations.AddAsync(reservation);
        Task<bool> resolve = reservations.TryResolveAsync(reservation.Id, ReservationState.Confirmed, DateTime.Now);
        var cancel = reservations.TryCancelAsync(reservation.Id, "alice");
        await Task.WhenAll(resolve, cancel);
        if (!(await cancel).Cancelled || (await reservations.GetByIdAsync(reservation.Id))!.State != ReservationState.Cancelled)
            throw new Exception("Concurrent confirmation overwrote cancellation");
    }
    Check(true, "50 concurrent confirmation/cancellation races preserve cancelled state");

    var stopping = await pendingService.RequestReservationAsync(model, "alice");
    await pendingService.StopAsync().WaitAsync(TimeSpan.FromSeconds(5));
    Check((await reservations.GetByIdAsync(stopping.ReservationId))!.State == ReservationState.Pending,
        "shutdown interrupts pending timer");
    Check(!File.Exists(Receipt(stopping.ReservationId)), "shutdown does not generate pending receipt");
}
finally
{
    await pendingService.StopAsync();
    await immediateService.StopAsync();
    await using var conn = await db.OpenAsync();
    await using var cmd = conn.CreateCommand();
    cmd.CommandText = "DELETE FROM Reservas WHERE VehicleModelName = @model; DELETE FROM Vehiculos WHERE ModelName = @model;";
    cmd.Parameters.AddWithValue("@model", model);
    await cmd.ExecuteNonQueryAsync();
    if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
}
