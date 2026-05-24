using Discounts.Application.Models.Pagination;
using Discounts.Application.Repositories;
using Discounts.Domain.Entities;
using Discounts.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Discounts.Infrastructure.Repositories
{
    public class CategoryRepository : BaseRepository<Category> ,ICategoryRepository
    {
        public CategoryRepository(DiscountsContext context) : base(context) {}

        public Task<List<Category>> GetByIdsAsync(List<int> ids, CancellationToken cancellationToken)
        {
            return _dbSet
                .Where(c => ids.Contains(c.Id))
                .ToListAsync(cancellationToken);
        }

        public async Task<PaginatedResult<Category>> GetCategoriesWithSearchPaginatedAsync(QueryParameters queryParameters, CancellationToken cancellationToken)
        {
            var query = _dbSet.AsQueryable();

            if (!string.IsNullOrWhiteSpace(queryParameters.Search))
            {
                query = _dbSet.Where(x =>
                    EF.Functions.Like(x.Name, $"%{queryParameters.Search}%")
                );
            }

            var totalCount = await query.CountAsync(cancellationToken).ConfigureAwait(false);

            var entities = await query
                .Skip(((queryParameters.Page - 1) * queryParameters.PageSize))
                .Take(queryParameters.PageSize)
                .ToListAsync(cancellationToken).ConfigureAwait(false);

            var result = new PaginatedResult<Category>()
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
