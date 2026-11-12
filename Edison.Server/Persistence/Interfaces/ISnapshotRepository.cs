using Edison.Common.Models;

namespace Edison.Server.Persistence.Interfaces;

public interface ISnapshotRepository
{
    Task<SystemSnapshot> ReadAsync();
}

public record VersionedVehicle(VehicleDto Vehicle, long Version);

public record VersionedReservation(ReservationDto Reservation, long Version);

public record SnapshotSale(SaleDto Sale, long ReservationVersion);

public record SystemSnapshot(
    DateTimeOffset TakenAt,
    IReadOnlyList<VersionedVehicle> Vehicles,
    IReadOnlyList<VersionedReservation> Reservations,
    IReadOnlyList<SnapshotSale> Sales);
