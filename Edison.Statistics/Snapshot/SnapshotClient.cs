using Edison.Grpc.Snapshot;
using Edison.Statistics.Persistence;
using Grpc.Core;
using Grpc.Net.Client;
using CommonReservationState = Edison.Common.Models.ReservationState;

namespace Edison.Statistics.Snapshot;

public class SnapshotClient
{
    private const int SupportedContractVersion = 1;
    private static readonly TimeSpan CallTimeout = TimeSpan.FromSeconds(30);

    private readonly string _url;
    private readonly string _internalKey;

    public SnapshotClient(string url, string internalKey)
    {
        _url = url;
        _internalKey = internalKey;
    }

    public async Task<StatisticsState> GetInitialStateAsync(CancellationToken cancellationToken)
    {
        using GrpcChannel channel = GrpcChannel.ForAddress(_url);
        var client = new Edison.Grpc.Snapshot.Snapshot.SnapshotClient(channel);
        var headers = new Metadata { { "x-internal-key", _internalKey } };

        SnapshotResponse response = await client.GetSnapshotAsync(
            new SnapshotRequest(),
            headers: headers,
            deadline: DateTime.UtcNow.Add(CallTimeout),
            cancellationToken: cancellationToken);

        if (response.ContractVersion != SupportedContractVersion)
            throw new InvalidOperationException($"El principal envió un snapshot con versión de contrato {response.ContractVersion} no soportada.");

        return new StatisticsState
        {
            ContractVersion = response.ContractVersion,
            SnapshotTakenAt = response.TakenAt.ToDateTimeOffset(),
            Vehicles = response.Vehicles.Select(ToRecord).ToDictionary(v => v.ModelName),
            Reservations = response.Reservations.Select(ToRecord).ToDictionary(r => r.ReservationId),
            Sales = response.Sales.Select(ToRecord).ToDictionary(s => s.SaleId),
            ProcessedEventIds = new HashSet<Guid>()
        };
    }

    private static VehicleRecord ToRecord(VehicleSnapshot vehicle)
    {
        return new VehicleRecord
        {
            ModelName = vehicle.ModelName,
            Price = vehicle.Price,
            Stock = vehicle.Stock,
            ReservedUnits = vehicle.ReservedUnits,
            IsActive = vehicle.IsActive,
            Version = vehicle.Version
        };
    }

    private static ReservationRecord ToRecord(ReservationSnapshot reservation)
    {
        return new ReservationRecord
        {
            ReservationId = Guid.Parse(reservation.ReservationId),
            VehicleModelName = reservation.VehicleModelName,
            RequestingUsername = reservation.RequestingUsername,
            State = (CommonReservationState)reservation.State,
            ReservedPrice = reservation.HasReservedPrice ? reservation.ReservedPrice : null,
            CreationDate = reservation.CreationDate.ToDateTimeOffset(),
            LastUpdateDate = reservation.LastUpdateDate.ToDateTimeOffset(),
            Version = reservation.Version
        };
    }

    private static SaleRecord ToRecord(SaleSnapshot sale)
    {
        return new SaleRecord
        {
            SaleId = Guid.Parse(sale.SaleId),
            PaymentId = Guid.Parse(sale.PaymentId),
            ReservationId = Guid.Parse(sale.ReservationId),
            ReservationVersion = sale.ReservationVersion,
            VehicleModelName = sale.VehicleModelName,
            VehicleDescription = sale.VehicleDescription,
            BuyerUsername = sale.BuyerUsername,
            Amount = sale.Amount,
            SoldAt = sale.SoldAt.ToDateTimeOffset()
        };
    }
}
