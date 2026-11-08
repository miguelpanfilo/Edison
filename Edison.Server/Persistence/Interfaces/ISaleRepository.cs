using Edison.Common.Models;
using Edison.Common.Protocol;

namespace Edison.Server.Persistence.Interfaces;

public interface ISaleRepository
{
    Task<(StatusCode Status, SaleDto? Sale)> TryRegisterAsync(Guid paymentId, Guid reservationId, int amount, DateTime soldAt);
}
