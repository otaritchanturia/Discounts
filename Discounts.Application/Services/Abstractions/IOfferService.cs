using Discounts.Application.Models.Offer;
using Discounts.Application.Models.Pagination;
using Discounts.Domain.Enums;

namespace Discounts.Application.Services.Abstractions
{
    public interface IOfferService
    {
        Task<PaginatedResult<OfferDTO>> GetAllOfferWithDetailsAsync(QueryParameters queryParameters, CancellationToken cancellationToken);
        Task<OfferDTO> GetOfferWithDetailsAsync(int id, CancellationToken cancellationToken);
        Task DeleteOfferAsync(int id, CancellationToken cancellationToken);
        Task<OfferDTO> CreateOfferAsync(int merchantId,CreateOfferRequest model, CancellationToken cancellationToken);
        Task<OfferDTO> UpdateOfferAsync(int id,int merchantId, UpdateOfferRequest model, CancellationToken cancellationToken);
        Task<int> CleanExpiredOffers(CancellationToken cancellationToken);
        Task<int> CountOffers(CancellationToken cancellationToken);
        Task ChangeOfferStatusAsync(int id, OfferStatus status, CancellationToken cancellationToken);
        Task<PaginatedResult<OfferDTO>> GetPendingOffersPaginatedAsync(QueryParameters queryParameters, CancellationToken cancellationToken);
        Task<OfferStatisticsDto> GenerateOfferStatisticsAsync(int id, CancellationToken cancellationToken);
        Task<PaginatedResult<OfferDTO>> GetOffersByMerchantIdWithSearchSortingWithDetailsPaginatedAsync(int merchantId, QueryParameters queryParameters, CancellationToken cancellationToken);
        Task<PaginatedResult<OfferDTO>> GetOffersWithStatusWithSearchPaginatedAsync(QueryParameters queryParameters, List<int> categoryIds,int? minPrice,int? maxPrice, OfferStatus status, bool? ascending, CancellationToken cancellationToken);

    }
}
