using System.Linq.Expressions;
using Discounts.Application.Models.Pagination;
using Discounts.Application.Repositories;
using Discounts.Domain.Entities;
using Discounts.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Discounts.Infrastructure.Repositories
{
    public class PurchaseRepository : BaseRepository<Purchase>, IPurchaseRepository
    {
        public PurchaseRepository(DiscountsContext context) : base(context){}

        public async Task<PaginatedResult<Purchase>> GetAllWithDetailsPaginatedAsync(int page, int pageSize,CancellationToken cancellationToken)
        {
            var query = _dbSet.AsNoTracking().Include(x => x.Offer).Include(x => x.Customer);

            var entities = await query
                .Skip(((page - 1) * pageSize))
                .Take(pageSize)
                .ToListAsync(cancellationToken).ConfigureAwait(false);

            var totalCount = await query.CountAsync(cancellationToken).ConfigureAwait(false);

            var result = new PaginatedResult<Purchase>()
            {
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                CurrentItems = entities.Count,
                Items = entities
            };

            return result;
        }

        public Task<Purchase?> GetByIdWithDetailsAsync(int id,CancellationToken cancellationToken)
        {
            return _dbSet
                .Include(x => x.Customer)
                .Include(x => x.Offer)
                .ThenInclude(x => x.Categories)
                .FirstOrDefaultAsync(x => x.Id == id,cancellationToken);
        }

        public async Task<PaginatedResult<Purchase>> GetAllByConditionWithSearchPaginatedAsync(Expression<Func<Purchase, bool>> predicate, QueryParameters queryParameters, CancellationToken cancellationToken)
        {
            var query = _dbSet.AsNoTracking()
                .Include(x => x.Offer)
                .Include(x => x.Customer)
                .OrderByDescending(x => x.PurchaseDate)
                .Where(predicate);

            if (!string.IsNullOrWhiteSpace(queryParameters.Search))
            {
                query = query.Where(x =>
                    EF.Functions.Like(x.Customer.FirstName, $"%{queryParameters.Search}%") ||
                    EF.Functions.Like(x.Customer.LastName, $"%{queryParameters.Search}%") ||
                    EF.Functions.Like(x.Offer.Title, $"%{queryParameters.Search}%"));
            }

            var totalCount = await query.CountAsync(cancellationToken).ConfigureAwait(false);

            var entities = await query
                .Skip(((queryParameters.Page - 1) * queryParameters.PageSize))
                .Take(queryParameters.PageSize)
                .ToListAsync(cancellationToken).ConfigureAwait(false);

            var result = new PaginatedResult<Purchase>()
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
