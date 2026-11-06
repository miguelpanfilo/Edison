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
        => _saleRepository.TryRegisterAsync(paymentId, reservationId, amount, soldAt);
}
