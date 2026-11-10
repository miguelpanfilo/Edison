using Edison.Common.Models;

namespace Edison.Statistics.Persistence;

// Everything the service keeps on disk. Entities and processed event ids live in the same file,
// so a single atomic write records an event's effect together with its deduplication.
public class StatisticsState
{
    public required int ContractVersion { get; set; }
    public required DateTimeOffset SnapshotTakenAt { get; set; }
    public required Dictionary<string, VehicleRecord> Vehicles { get; set; }
    public required Dictionary<Guid, ReservationRecord> Reservations { get; set; }
    public required Dictionary<Guid, SaleRecord> Sales { get; set; }
    public required HashSet<Guid> ProcessedEventIds { get; set; }
}

public class VehicleRecord
{
    public required string ModelName { get; set; }
    public required int Price { get; set; }
    public required int Stock { get; set; }
    public required int ReservedUnits { get; set; }
    public required bool IsActive { get; set; }
    public required long Version { get; set; }
}

public class ReservationRecord
{
    public required Guid ReservationId { get; set; }
    public required string VehicleModelName { get; set; }
    public required string RequestingUsername { get; set; }
    public required ReservationState State { get; set; }
    public required int? ReservedPrice { get; set; }
    public required DateTimeOffset CreationDate { get; set; }
    public required DateTimeOffset LastUpdateDate { get; set; }
    public required long Version { get; set; }
}

public class SaleRecord
{
    public required Guid SaleId { get; set; }
    public required Guid PaymentId { get; set; }
    public required Guid ReservationId { get; set; }
    public required long ReservationVersion { get; set; }
    public required string VehicleModelName { get; set; }
    public required string VehicleDescription { get; set; }
    public required string BuyerUsername { get; set; }
    public required int Amount { get; set; }
    public required DateTimeOffset SoldAt { get; set; }
}
