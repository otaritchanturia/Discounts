using Discounts.Application.Models.Pagination;
using Discounts.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Discounts.Infrastructure.Repositories
{
    public class UserRepository<T> : BaseRepository<T> where T : class, IUser
    {
        public UserRepository(DbContext context) : base(context) { }

        public Task<List<T>> GetAllWithDetails(CancellationToken cancellationToken)
        {
            return _dbSet
                .AsNoTracking()
                .Include(x => x.User)
                .ToListAsync(cancellationToken);
        }

        public Task<T?> GetWithDetails(int id, CancellationToken cancellationToken)
        {
            return _dbSet
                .Include(x => x.User)
                .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        }

        public async Task<PaginatedResult<T>> GetPaginatedWithUserAsync(QueryParameters queryParameters,CancellationToken cancellationToken)
        {
            IQueryable<T> query = _dbSet
                .Include(x => x.User)
                .OrderByDescending(x => x.CreatedAt);

            if (!string.IsNullOrWhiteSpace(queryParameters.Search))
            {
                query = query.Where(x =>
                    EF.Functions.Like(x.User.UserName, $"%{queryParameters.Search}%")
                );
            }

            var totalCount = await query.CountAsync(cancellationToken).ConfigureAwait(false);

            var entities = await query
                .Skip(((queryParameters.Page- 1)* queryParameters.PageSize))
                .Take(queryParameters.PageSize)
                .ToListAsync(cancellationToken).ConfigureAwait(false);

            var result = new PaginatedResult<T>()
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
