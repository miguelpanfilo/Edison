using Edison.Common.Models;
using Edison.Common.Protocol;
using Edison.Server.Persistence;
using Edison.Server.Services;
using Edison.Server.Storage;

string connection = Environment.GetEnvironmentVariable("EDISON_TEST_DB")
    ?? throw new InvalidOperationException("Set EDISON_TEST_DB to a disposable MySQL database initialized with schema.sql.");
var db = new DatabaseConnection(connection);
var vehicles = new VehicleRepository(db);
string prefix = "concurrency-" + Guid.NewGuid().ToString("N");
string folder = Path.Combine(Path.GetTempPath(), prefix);
var service = new VehicleService(vehicles, new ImageStorage(folder));
var models = new List<string>();

VehicleDto Model(string name) => new()
{
    ModelName = name, Description = "Original", Price = 100,
    PromisedDeliveryDate = DateTime.Today.AddDays(1), Stock = 1, CreatorUsername = "owner"
};

void Check(bool condition, string message)
{
    if (!condition) throw new Exception(message);
    Console.WriteLine("PASS: " + message);
}

async Task<string> AddModelAsync(string suffix)
{
    string name = prefix + "-" + suffix;
    models.Add(name);
    if (!await vehicles.TryAddAsync(Model(name))) throw new Exception("Unable to create test model");
    return name;
}

// Pause after the first operation has read its row, before it writes it back.
// Give the competing operation time to reach the database if it is not serialized.
async Task RunOverlappingAsync(Func<Action, Task> firstOperation, Func<Task> secondOperation)
{
    var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    using var resume = new ManualResetEventSlim();
    Task first = Task.Run(() => firstOperation(() =>
    {
        entered.TrySetResult();
        if (!resume.Wait(TimeSpan.FromSeconds(10))) throw new TimeoutException("Paused operation timed out");
    }));
    Task second = Task.CompletedTask;
    try
    {
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
        second = secondOperation();
        await Task.WhenAny(second, Task.Delay(200));
    }
    finally
    {
        resume.Set();
        await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(10));
    }
}

try
{
    string edit = await AddModelAsync("edit-reserve");
    bool reserved = false;
    await RunOverlappingAsync(
        pause => vehicles.TryUpdateAsync(edit, v => { v.Description = "Edited"; pause(); }),
        async () => { reserved = await vehicles.TryReserveUnitAsync(edit); });
    Check(reserved && (await vehicles.GetByNameAsync(edit))!.ReservedUnits == 1,
        "editing cannot overwrite a concurrent reservation");
    Check(!await vehicles.TryReserveUnitAsync(edit), "stock 1 cannot be reserved twice after editing");

    bool released = false;
    await RunOverlappingAsync(
        pause => vehicles.TryUpdateAsync(edit, v => { v.ImagePath = "updated.jpg"; pause(); }),
        async () => { released = await vehicles.TryReleaseUnitAsync(edit); });
    Check(released && (await vehicles.GetByNameAsync(edit))!.ReservedUnits == 0,
        "image association cannot overwrite a concurrent release");

    string deleting = await AddModelAsync("delete-reserve");
    bool removed = false;
    bool reservedDuringDelete = false;
    await RunOverlappingAsync(
        async pause =>
        {
            var result = await vehicles.TryRemoveAsync(deleting, v =>
            {
                bool allowed = v.CreatorUsername == "owner" && v.ReservedUnits == 0;
                pause();
                return allowed;
            });
            removed = result.Removed;
        },
        async () => { reservedDuringDelete = await vehicles.TryReserveUnitAsync(deleting); });
    Check(removed && !reservedDuringDelete && await vehicles.GetByNameAsync(deleting) == null,
        "a deletion cannot succeed together with a concurrent reservation");

    string occupied = await AddModelAsync("occupied");
    await vehicles.TryReserveUnitAsync(occupied);
    Check(await service.DeleteAsync(occupied, "owner") == StatusCode.OperationNotAllowed,
        "deletion is rejected when the reservation wins first");

    string duplicate = prefix + "-duplicate";
    models.Add(duplicate);
    var results = await Task.WhenAll(Enumerable.Range(0, 8)
        .Select(_ => service.AddAsync(Model(duplicate), "owner")));
    Check(results.Count(s => s == StatusCode.Ok) == 1 &&
          results.Count(s => s == StatusCode.VehicleAlreadyExists) == 7,
        "concurrent duplicate models return one success and seven already-exists responses");
    Check(!await new VehicleRepository(db).TryAddAsync(Model(duplicate)),
        "MySQL duplicate-key errors also return false from another repository instance");

    string failed = await AddModelAsync("failed-callback");
    try
    {
        await vehicles.TryUpdateAsync(failed, _ => throw new InvalidOperationException("injected update failure"));
        throw new Exception("Expected update callback failure");
    }
    catch (InvalidOperationException ex) when (ex.Message == "injected update failure") { }
    Check(await vehicles.TryReserveUnitAsync(failed).WaitAsync(TimeSpan.FromSeconds(5)),
        "a failed update releases the semaphore");

    try
    {
        await vehicles.TryRemoveAsync(failed, _ => throw new InvalidOperationException("injected predicate failure"));
        throw new Exception("Expected predicate failure");
    }
    catch (InvalidOperationException ex) when (ex.Message == "injected predicate failure") { }
    Check(await vehicles.TryReleaseUnitAsync(failed).WaitAsync(TimeSpan.FromSeconds(5)),
        "a failed delete predicate releases the semaphore");
}
finally
{
    await using var conn = await db.OpenAsync();
    foreach (string model in models)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM Vehiculos WHERE ModelName = @model";
        cmd.Parameters.AddWithValue("@model", model);
        await cmd.ExecuteNonQueryAsync();
    }
    if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
}
