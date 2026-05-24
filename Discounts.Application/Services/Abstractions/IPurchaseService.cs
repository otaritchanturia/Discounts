using Discounts.Application.Models.Pagination;
using Discounts.Application.Models.Purchase;

namespace Discounts.Application.Services.Abstractions
{
    public interface IPurchaseService
    {
        Task<PaginatedResult<PurchaseDTO>> GetPurchasesAsync(CancellationToken cancellationToken, int page = 1, int pageSize = 10);
        Task<PurchaseDTO> GetPurchaseWithDetailsAsync(int id, CancellationToken cancellationToken);
        Task<PurchaseDTO> CreatePurchaseAsync(CreatePurchaseRequest model,int customerId, CancellationToken cancellationToken);
        Task DeletePurchaseAsync(int id, CancellationToken cancellationToken);
        Task<PaginatedResult<PurchaseDTO>> GetPurchasesByMerchantWithDetailsAsync(int merchantId, QueryParameters queryParameters, CancellationToken cancellationToken);
        Task PurchaseFromReservation(int id,int customerId, CancellationToken cancellationToken);
        Task<PaginatedResult<PurchaseDTO>> GetPurchasesByCustomerAsync(int id,QueryParameters queryParameters, CancellationToken cancellationToken);
    }
}
