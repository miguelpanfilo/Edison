using Edison.Common.Models;
using Edison.Common.Protocol;

namespace Edison.Server.Services.Interfaces;

public interface ISaleService
{
    Task<(StatusCode Status, SaleDto? Sale)> RegisterAsync(Guid paymentId, Guid reservationId, int amount, DateTime soldAt);
}
