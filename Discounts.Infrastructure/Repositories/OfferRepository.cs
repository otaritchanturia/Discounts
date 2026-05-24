using System.Linq.Expressions;
using Discounts.Application.Models.Offer;
using Discounts.Application.Models.Pagination;
using Discounts.Application.Repositories;
using Discounts.Domain.Entities;
using Discounts.Domain.Enums;
using Discounts.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Discounts.Infrastructure.Repositories
{
    public class OfferRepository :BaseRepository<Offer>,IOfferRepository
    {
        public OfferRepository(DiscountsContext context) : base(context){}

        public Task<List<Offer>> GetAllWithDetailsAsync(CancellationToken cancellationToken)
        {
            return _dbSet
                .AsNoTracking()
                .Include(x => x.Categories)
                .Include(x => x.Merchant)
                .Include(x => x.Purchases)
                .ToListAsync(cancellationToken);
        }

        public async Task<OfferStatisticsDto> GenerateOfferStatisticsAsync(int merchantId, CancellationToken ct)
        {
            var stats = await _dbSet
                .AsNoTracking()
                .Where(o => o.MerchantId == merchantId)
                .GroupBy(_ => 1)
                .Select(g => new OfferStatisticsDto
                {
                    ActiveCount = g.Count(o => o.Status == OfferStatus.Approved),
                    ExpiredCount = g.Count(o => o.Status == OfferStatus.Expired),

                    ActiveRevenue = g
                        .Where(o => o.Status == OfferStatus.Approved)
                        .SelectMany(o => o.Purchases)
                        .Sum(p => (decimal?)p.PurchaseTotal) ?? 0m,

                    ExpiredRevenue = g
                        .Where(o => o.Status == OfferStatus.Expired)
                        .SelectMany(o => o.Purchases)
                        .Sum(p => (decimal?)p.PurchaseTotal) ?? 0m
                })
                .FirstOrDefaultAsync(ct).ConfigureAwait(false);

            return stats ?? new OfferStatisticsDto();
        }

        public Task<Offer?> GetWithDetailsAsync(int id,CancellationToken cancellationToken)
        {
            return _dbSet
                .Include(x => x.Categories)
                .Include(x => x.Merchant)
                .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        }

        public Task<List<Offer>> GetAllTrackedByConditionAsync(Expression<Func<Offer, bool>> predicate,CancellationToken cancellationToken)
        {
            return _dbSet
                .Where(predicate)
                .Include(x => x.Categories)
                .Include(x => x.Merchant)
                .ToListAsync(cancellationToken);
        }
        public async Task<bool> TryDecrementQuantityAsync(int offerId,int quantity,CancellationToken cancellationToken)
        {
            var affected = await _context.Database.ExecuteSqlInterpolatedAsync($@"UPDATE Offers SET Quantity = Quantity - {quantity} WHERE Id = {offerId} AND Quantity >= {quantity}", cancellationToken).ConfigureAwait(false);

            return affected == 1;
        }

        public async Task<PaginatedResult<Offer>> GetOffersByStatusWithSearchPaginatedAsync(QueryParameters queryParameters,int minPrice,int maxPrice,bool? ascending,OfferStatus status, IEnumerable<int>? categoryIds, CancellationToken cancellationToken)
        {
             var query = _dbSet
            .Where(x => x.Status == status)
            .Include(x => x.Merchant)
            .Include(x => x.Categories)
            .Where(x => x.DiscountedPrice >= minPrice && x.DiscountedPrice <= maxPrice);

            if (ascending == true)
            {
                query = query.OrderBy(x => x.DiscountedPrice);
            }
            else if(ascending == false)
            {
                query = query.OrderByDescending(x => x.DiscountedPrice);
            }
            else
            {
                query = query.OrderByDescending(x => x.CreatedAt);
            }

            if (!string.IsNullOrWhiteSpace(queryParameters.Search))
            {
                query = query.Where(x => EF.Functions.Like(x.Title, $"%{queryParameters.Search}%"));
            }

            if (categoryIds != null && categoryIds.Any())
            {
                query = query.Where(x => x.Categories.Any(c => categoryIds.Contains(c.Id)));
            }
            var totalCount = await query.CountAsync(cancellationToken).ConfigureAwait(false);
            var entities = await query.Skip((queryParameters.Page - 1) * queryParameters.PageSize)
                                      .Take(queryParameters.PageSize)
                                      .ToListAsync(cancellationToken).ConfigureAwait(false);

            return new PaginatedResult<Offer>
            {
                Page = queryParameters.Page,
                PageSize = queryParameters.PageSize,
                TotalCount = totalCount,
                CurrentItems = entities.Count,
                Items = entities
            };
        }

        public async Task<PaginatedResult<Offer>> GetByConditionPaginatedOffersAsync(Expression<Func<Offer,bool>> predicate, QueryParameters queryParameters, CancellationToken cancellationToken)
        {
            IQueryable<Offer> query = _dbSet
                .Where(predicate)
                .Include(x => x.Merchant)
                .Include(x => x.Categories)
                .OrderByDescending(x => x.CreatedAt);

            if (!string.IsNullOrWhiteSpace(queryParameters.Search))
            {
                query = query.Where(x =>
                    EF.Functions.Like(x.Title, $"%{queryParameters.Search}%")
                );
            }

            var totalCount = await query.CountAsync(cancellationToken).ConfigureAwait(false);

            var entities = await query
                .Skip(((queryParameters.Page - 1) * queryParameters.PageSize))
                .Take(queryParameters.PageSize)
                .ToListAsync(cancellationToken).ConfigureAwait(false);

            var result = new PaginatedResult<Offer>()
            {
                Page = queryParameters.Page,
                PageSize = queryParameters.PageSize,
                TotalCount = totalCount,
                CurrentItems = entities.Count,
                Items = entities
            };

            return result;
        }
    }
}
