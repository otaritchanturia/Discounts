using System.Linq.Expressions;
using Discounts.Application.Models.Pagination;
using Microsoft.EntityFrameworkCore;

namespace Discounts.Infrastructure.Repositories
{
    public class BaseRepository<T> where T : class
    {
        protected readonly DbContext _context;
        protected readonly DbSet<T> _dbSet;

        public BaseRepository(DbContext context)
        {
            _context = context;
            _dbSet = _context.Set<T>();
        }

        public Task<List<T>> GetAllAsync(CancellationToken cancellationToken)
        {
            return _dbSet.ToListAsync(cancellationToken);
        }

        public Task<int> GetTotalCount(CancellationToken cancellationToken)
        {
            return _dbSet.CountAsync(cancellationToken);
        }

        public async Task<PaginatedResult<T>> GetAllPaginatedAsync(QueryParameters queryParameters, CancellationToken cancellationToken)
        {
            var query = _dbSet.AsNoTracking();
            var totalCount = await query.CountAsync(cancellationToken).ConfigureAwait(false);

            var result = await query
                .Skip((queryParameters.Page - 1) * queryParameters.PageSize)
                .Take(queryParameters.PageSize)
                .ToListAsync(cancellationToken).ConfigureAwait(false);

            var pagedResult = new PaginatedResult<T>()
            {
                Items = result,
                TotalCount = totalCount,
                PageSize = queryParameters.PageSize,
                Page = queryParameters.Page,
                CurrentItems = result.Count
            };

            return pagedResult;
        }

        public Task<List<T>> GetByConditionAsync(Expression<Func<T,bool>> expression,CancellationToken cancellationToken)
        {
            return _dbSet.AsNoTracking().Where(expression).ToListAsync(cancellationToken);
        }

        public Task<bool> ExistsAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken)
        {
            return _dbSet.AsNoTracking().AnyAsync(predicate, cancellationToken);
        }

        public ValueTask<T?> GetByIdAsync(CancellationToken cancellationToken, params object[] key)
        {
            return _dbSet.FindAsync(key, cancellationToken);
        }

        public void Delete(T entity)
        {
            _dbSet.Remove(entity);
        }

        public async Task<T> AddAsync(T entity, CancellationToken cancellationToken)
        {
            await _dbSet.AddAsync(entity, cancellationToken).ConfigureAwait(false);
            return entity;
        }

        public T Update(T entity)
        {
            _dbSet.Update(entity);
            return entity;
        }
    }
}
