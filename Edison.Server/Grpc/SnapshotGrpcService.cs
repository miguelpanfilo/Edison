using System.Security.Cryptography;
using System.Text;
using Edison.Common.Models;
using Edison.Grpc.Snapshot;
using Edison.Server.Configuration;
using Edison.Server.Persistence.Interfaces;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using GrpcReservationState = Edison.Grpc.Snapshot.ReservationState;

namespace Edison.Server.Grpc;

public class SnapshotGrpcService : Snapshot.SnapshotBase
{
    private const int ContractVersion = 1;

    private readonly ISnapshotRepository _snapshots;

    public SnapshotGrpcService(ISnapshotRepository snapshots)
    {
        _snapshots = snapshots;
    }

    public override async Task<SnapshotResponse> GetSnapshot(SnapshotRequest request, ServerCallContext context)
    {
        ValidateInternalKey(context);

        SystemSnapshot snapshot = await _snapshots.ReadAsync();
        var response = new SnapshotResponse
        {
            ContractVersion = ContractVersion,
            TakenAt = Timestamp.FromDateTimeOffset(snapshot.TakenAt)
        };
        response.Vehicles.AddRange(snapshot.Vehicles.Select(ToMessage));
        response.Reservations.AddRange(snapshot.Reservations.Select(ToMessage));
        response.Sales.AddRange(snapshot.Sales.Select(ToMessage));
        return response;
    }

    private static VehicleSnapshot ToMessage(VersionedVehicle item)
    {
        return new VehicleSnapshot
        {
            ModelName = item.Vehicle.ModelName,
            Price = item.Vehicle.Price,
            Stock = item.Vehicle.Stock,
            ReservedUnits = item.Vehicle.ReservedUnits,
            IsActive = item.Vehicle.IsActive,
            Version = item.Version
        };
    }

    private static ReservationSnapshot ToMessage(VersionedReservation item)
    {
        var message = new ReservationSnapshot
        {
            ReservationId = item.Reservation.Id.ToString(),
            VehicleModelName = item.Reservation.VehicleModelName,
            RequestingUsername = item.Reservation.RequestingUsername,
            State = (GrpcReservationState)item.Reservation.State,
            CreationDate = ToTimestamp(item.Reservation.CreationDate),
            LastUpdateDate = ToTimestamp(item.Reservation.LastUpdateDate),
            Version = item.Version
        };
        if (item.Reservation.ReservedPrice is int price)
            message.ReservedPrice = price;
        return message;
    }

    private static SaleSnapshot ToMessage(SnapshotSale item)
    {
        return new SaleSnapshot
        {
            SaleId = item.Sale.Id.ToString(),
            PaymentId = item.Sale.PaymentId.ToString(),
            ReservationId = item.Sale.ReservationId.ToString(),
            ReservationVersion = item.ReservationVersion,
            VehicleModelName = item.Sale.VehicleModelName,
            VehicleDescription = item.Sale.VehicleDescription,
            BuyerUsername = item.Sale.BuyerUsername,
            Amount = item.Sale.Amount,
            SoldAt = ToTimestamp(item.Sale.SoldAt)
        };
    }

    // MySQL returns the server's local time without offset; it is converted with the server's time zone.
    private static Timestamp ToTimestamp(DateTime localTime)
    {
        return Timestamp.FromDateTimeOffset(new DateTimeOffset(DateTime.SpecifyKind(localTime, DateTimeKind.Local)));
    }

    private static void ValidateInternalKey(ServerCallContext context)
    {
        string? key = context.RequestHeaders.GetValue("x-internal-key");
        if (key == null || !CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(key), Encoding.UTF8.GetBytes(ServerConfig.InternalApiKey)))
            throw new RpcException(new Status(StatusCode.Unauthenticated, "Clave interna inválida."));
    }
}
