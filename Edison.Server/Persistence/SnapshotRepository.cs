using System.Data;
using Edison.Common.Models;
using Edison.Server.Persistence.Interfaces;
using MySqlConnector;

namespace Edison.Server.Persistence;

public class SnapshotRepository : ISnapshotRepository
{
    private readonly DatabaseConnection _db;

    public SnapshotRepository(DatabaseConnection db)
    {
        _db = db;
    }

    // Snapshot starts the transaction WITH CONSISTENT SNAPSHOT: the three queries see the same committed state
    // without locking rows, so reservations and sales keep running during the read.
    public async Task<SystemSnapshot> ReadAsync()
    {
        await using MySqlConnection conn = await _db.OpenAsync();
        await using MySqlTransaction tx = await conn.BeginTransactionAsync(IsolationLevel.Snapshot, isReadOnly: true);
        DateTimeOffset takenAt = DateTimeOffset.Now;

        List<VersionedVehicle> vehicles = await ReadVehiclesAsync(conn, tx);
        List<VersionedReservation> reservations = await ReadReservationsAsync(conn, tx);
        List<SnapshotSale> sales = await ReadSalesAsync(conn, tx);

        await tx.CommitAsync();
        return new SystemSnapshot(takenAt, vehicles, reservations, sales);
    }

    private static async Task<List<VersionedVehicle>> ReadVehiclesAsync(MySqlConnection conn, MySqlTransaction tx)
    {
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText =
            "SELECT ModelName, Description, Price, PromisedDeliveryDate, Stock, ReservedUnits, ImagePath, CreatorUsername, IsActive, Version " +
            "FROM Vehiculos ORDER BY ModelName";
        await using MySqlDataReader reader = await cmd.ExecuteReaderAsync();
        var vehicles = new List<VersionedVehicle>();
        while (await reader.ReadAsync())
        {
            var vehicle = new VehicleDto
            {
                ModelName = reader.GetString("ModelName"),
                Description = reader.GetString("Description"),
                Price = reader.GetInt32("Price"),
                PromisedDeliveryDate = reader.GetDateTime("PromisedDeliveryDate"),
                Stock = reader.GetInt32("Stock"),
                ReservedUnits = reader.GetInt32("ReservedUnits"),
                ImagePath = reader.IsDBNull(reader.GetOrdinal("ImagePath")) ? null : reader.GetString("ImagePath"),
                CreatorUsername = reader.GetString("CreatorUsername"),
                IsActive = reader.GetBoolean("IsActive")
            };
            vehicles.Add(new VersionedVehicle(vehicle, reader.GetInt64("Version")));
        }
        return vehicles;
    }

    private static async Task<List<VersionedReservation>> ReadReservationsAsync(MySqlConnection conn, MySqlTransaction tx)
    {
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText =
            "SELECT Id, VehicleModelName, RequestingUsername, CreationDate, State, LastUpdateDate, ReservedPrice, Version " +
            "FROM Reservas ORDER BY CreationDate, Id";
        await using MySqlDataReader reader = await cmd.ExecuteReaderAsync();
        var reservations = new List<VersionedReservation>();
        while (await reader.ReadAsync())
        {
            var reservation = new ReservationDto
            {
                Id = reader.GetGuid("Id"),
                VehicleModelName = reader.GetString("VehicleModelName"),
                RequestingUsername = reader.GetString("RequestingUsername"),
                CreationDate = reader.GetDateTime("CreationDate"),
                State = (ReservationState)reader.GetInt32("State"),
                LastUpdateDate = reader.GetDateTime("LastUpdateDate"),
                ReservedPrice = reader.IsDBNull(reader.GetOrdinal("ReservedPrice")) ? null : reader.GetInt32("ReservedPrice")
            };
            reservations.Add(new VersionedReservation(reservation, reader.GetInt64("Version")));
        }
        return reservations;
    }

    // Sold is a final state, so the current version of the reservation is the one the sale event carries.
    private static async Task<List<SnapshotSale>> ReadSalesAsync(MySqlConnection conn, MySqlTransaction tx)
    {
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText =
            "SELECT v.Id, v.PaymentId, v.ReservationId, v.VehicleModelName, v.VehicleDescription, v.BuyerUsername, " +
            "v.Amount, v.SoldAt, r.Version AS ReservationVersion " +
            "FROM Ventas v JOIN Reservas r ON r.Id = v.ReservationId ORDER BY v.SoldAt, v.Id";
        await using MySqlDataReader reader = await cmd.ExecuteReaderAsync();
        var sales = new List<SnapshotSale>();
        while (await reader.ReadAsync())
        {
            var sale = new SaleDto
            {
                Id = reader.GetGuid("Id"),
                PaymentId = reader.GetGuid("PaymentId"),
                ReservationId = reader.GetGuid("ReservationId"),
                VehicleModelName = reader.GetString("VehicleModelName"),
                VehicleDescription = reader.GetString("VehicleDescription"),
                BuyerUsername = reader.GetString("BuyerUsername"),
                Amount = reader.GetInt32("Amount"),
                SoldAt = reader.GetDateTime("SoldAt")
            };
            sales.Add(new SnapshotSale(sale, reader.GetInt64("ReservationVersion")));
        }
        return sales;
    }
}
