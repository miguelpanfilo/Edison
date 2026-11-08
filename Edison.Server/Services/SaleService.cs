using Edison.Common.Models;
using Edison.Common.Protocol;
using Edison.Server.Persistence.Interfaces;
using Edison.Server.Services.Interfaces;

namespace Edison.Server.Services;

public class SaleService : ISaleService
{
    private readonly ISaleRepository _saleRepository;

    public SaleService(ISaleRepository saleRepository)
    {
        _saleRepository = saleRepository;
    }

    public Task<(StatusCode Status, SaleDto? Sale)> RegisterAsync(
        Guid paymentId, Guid reservationId, int amount, DateTime soldAt)
    {
        if (paymentId == Guid.Empty || reservationId == Guid.Empty || amount <= 0)
            return Task.FromResult((StatusCode.InvalidData, (SaleDto?)null));

        return _saleRepository.TryRegisterAsync(paymentId, reservationId, amount, soldAt);
    }
}
