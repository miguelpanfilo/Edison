using Edison.Common.Models;
using Edison.Common.Protocol;
using Edison.Server.Persistence.Interfaces;
using MySqlConnector;

namespace Edison.Server.Persistence;

public class SaleRepository : ISaleRepository
{
    private readonly DatabaseConnection _db;

    public SaleRepository(DatabaseConnection db)
    {
        _db = db;
    }

    public async Task<(StatusCode Status, SaleDto? Sale)> TryRegisterAsync(
        Guid paymentId, Guid reservationId, int amount, DateTime soldAt)
    {
        await using MySqlConnection conn = await _db.OpenAsync();
        await using MySqlTransaction tx = await conn.BeginTransactionAsync();
        try
        {
            ReservationDto? reservation = await ReadReservationForUpdateAsync(conn, tx, reservationId);

            if (reservation == null)
                return (StatusCode.NotFound, null);

            if (reservation.State != ReservationState.Confirmed)
                return (StatusCode.OperationNotAllowed, null);

            if (reservation.ReservedPrice == null)
                return (StatusCode.OperationNotAllowed, null);

            if (reservation.ReservedPrice != amount)
                return (StatusCode.Conflict, null);

            SaleDto? existing = await ReadSaleByReservationAsync(conn, tx, reservationId);
            if (existing != null)
                return existing.PaymentId == paymentId
                    ? (StatusCode.Ok, existing)
                    : (StatusCode.Conflict, null);

            string vehicleDescription = await ReadVehicleDescriptionAsync(conn, tx, reservation.VehicleModelName);

            var sale = new SaleDto
            {
                Id = Guid.NewGuid(),
                PaymentId = paymentId,
                ReservationId = reservationId,
                VehicleModelName = reservation.VehicleModelName,
                VehicleDescription = vehicleDescription,
                BuyerUsername = reservation.RequestingUsername,
                Amount = amount,
                SoldAt = soldAt
            };

            await InsertSaleAsync(conn, tx, sale);

            int rows = await UpdateReservationStateAsync(conn, tx, reservationId, soldAt);
            if (rows != 1)
            {
                await tx.RollbackAsync();
                return (StatusCode.OperationNotAllowed, null);
            }

            await tx.CommitAsync();
            return (StatusCode.Ok, sale);
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    private static async Task<ReservationDto?> ReadReservationForUpdateAsync(
        MySqlConnection conn, MySqlTransaction tx, Guid reservationId)
    {
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText =
            "SELECT Id, VehicleModelName, RequestingUsername, State, ReservedPrice " +
            "FROM Reservas WHERE Id = @id FOR UPDATE";
        cmd.Parameters.AddWithValue("@id", reservationId.ToString());
        await using MySqlDataReader reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return null;
        return new ReservationDto
        {
            Id = reader.GetGuid("Id"),
            VehicleModelName = reader.GetString("VehicleModelName"),
            RequestingUsername = reader.GetString("RequestingUsername"),
            State = (ReservationState)reader.GetInt32("State"),
            ReservedPrice = reader.IsDBNull(reader.GetOrdinal("ReservedPrice"))
                ? null
                : reader.GetInt32("ReservedPrice")
        };
    }

    private static async Task<SaleDto?> ReadSaleByReservationAsync(
        MySqlConnection conn, MySqlTransaction tx, Guid reservationId)
    {
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText =
            "SELECT Id, PaymentId, VehicleModelName, VehicleDescription, BuyerUsername, Amount, SoldAt " +
            "FROM Ventas WHERE ReservationId = @reservationId";
        cmd.Parameters.AddWithValue("@reservationId", reservationId.ToString());
        await using MySqlDataReader reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return null;
        return new SaleDto
        {
            Id = reader.GetGuid("Id"),
            PaymentId = reader.GetGuid("PaymentId"),
            ReservationId = reservationId,
            VehicleModelName = reader.GetString("VehicleModelName"),
            VehicleDescription = reader.GetString("VehicleDescription"),
            BuyerUsername = reader.GetString("BuyerUsername"),
            Amount = reader.GetInt32("Amount"),
            SoldAt = reader.GetDateTime("SoldAt")
        };
    }

    private static async Task<string> ReadVehicleDescriptionAsync(
        MySqlConnection conn, MySqlTransaction tx, string modelName)
    {
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "SELECT Description FROM Vehiculos WHERE ModelName = @modelName";
        cmd.Parameters.AddWithValue("@modelName", modelName);
        return (string?)await cmd.ExecuteScalarAsync() ?? string.Empty;
    }

    private static async Task InsertSaleAsync(MySqlConnection conn, MySqlTransaction tx, SaleDto sale)
    {
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText =
            "INSERT INTO Ventas (Id, PaymentId, ReservationId, VehicleModelName, VehicleDescription, BuyerUsername, Amount, SoldAt) " +
            "VALUES (@id, @paymentId, @reservationId, @vehicleModelName, @vehicleDescription, @buyerUsername, @amount, @soldAt)";
        cmd.Parameters.AddWithValue("@id", sale.Id.ToString());
        cmd.Parameters.AddWithValue("@paymentId", sale.PaymentId.ToString());
        cmd.Parameters.AddWithValue("@reservationId", sale.ReservationId.ToString());
        cmd.Parameters.AddWithValue("@vehicleModelName", sale.VehicleModelName);
        cmd.Parameters.AddWithValue("@vehicleDescription", sale.VehicleDescription);
        cmd.Parameters.AddWithValue("@buyerUsername", sale.BuyerUsername);
        cmd.Parameters.AddWithValue("@amount", sale.Amount);
        cmd.Parameters.AddWithValue("@soldAt", sale.SoldAt);
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task<int> UpdateReservationStateAsync(
        MySqlConnection conn, MySqlTransaction tx, Guid reservationId, DateTime soldAt)
    {
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText =
            "UPDATE Reservas SET State = @sold, LastUpdateDate = @now " +
            "WHERE Id = @id AND State = @confirmed";
        cmd.Parameters.AddWithValue("@id", reservationId.ToString());
        cmd.Parameters.AddWithValue("@sold", (int)ReservationState.Sold);
        cmd.Parameters.AddWithValue("@confirmed", (int)ReservationState.Confirmed);
        cmd.Parameters.AddWithValue("@now", soldAt);
        return await cmd.ExecuteNonQueryAsync();
    }
}
