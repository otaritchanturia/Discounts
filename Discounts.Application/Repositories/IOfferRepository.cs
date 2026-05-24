using System.Linq.Expressions;
using Discounts.Application.Models.Offer;
using Discounts.Application.Models.Pagination;
using Discounts.Domain.Entities;
using Discounts.Domain.Enums;

namespace Discounts.Application.Repositories
{
    public interface IOfferRepository
    {
        Task<List<Offer>> GetAllAsync(CancellationToken cancellationToken);
        Task<List<Offer>> GetByConditionAsync(Expression<Func<Offer, bool>> expression, CancellationToken cancellationToken);
        void Delete(Offer entity);
        Task<bool> TryDecrementQuantityAsync(int offerId, int quantity, CancellationToken ct);
        Task<Offer> AddAsync(Offer entity, CancellationToken cancellationToken);
        ValueTask<Offer?> GetByIdAsync(CancellationToken cancellationToken, params object[] key);
        Task<List<Offer>> GetAllWithDetailsAsync(CancellationToken cancellationToken);
        Task<Offer?> GetWithDetailsAsync(int id, CancellationToken cancellationToken);
        Task<List<Offer>> GetAllTrackedByConditionAsync(Expression<Func<Offer, bool>> predicate, CancellationToken cancellationToken);
        Task<int> GetTotalCount(CancellationToken cancellationToken);
        Task<PaginatedResult<Offer>> GetByConditionPaginatedOffersAsync(Expression<Func<Offer, bool>> predicate, QueryParameters queryParameters, CancellationToken cancellationToken);
        Task<OfferStatisticsDto> GenerateOfferStatisticsAsync(int merchantId, CancellationToken ct);
        Task<PaginatedResult<Offer>> GetOffersByStatusWithSearchPaginatedAsync(QueryParameters queryParameters,int minPrice,int maxPrice,bool? ascending, OfferStatus status, IEnumerable<int>? categoryIds, CancellationToken cancellationToken);
    }
}
