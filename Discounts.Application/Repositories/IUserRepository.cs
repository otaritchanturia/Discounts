using System.Linq.Expressions;
using Discounts.Application.Models.Pagination;

namespace Discounts.Application.Repositories
{
    public interface IUserRepository<T> where T : class
    {
        Task<List<T>> GetAllAsync(CancellationToken cancellationToken);
        ValueTask<T?> GetByIdAsync(CancellationToken cancellationToken, params object[] key);
        void Delete(T entity);
        Task<T> AddAsync(T entity, CancellationToken cancellationToken);
        T Update(T entity);
        Task<bool> ExistsAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken);
        Task<List<T>> GetAllWithDetails(CancellationToken cancellationToken);
        Task<T?> GetWithDetails(int id, CancellationToken cancellationToken);
        Task<T?> GetWithAllDetails(int id, CancellationToken cancellationToken);
        Task<PaginatedResult<T>> GetPaginatedWithUserAsync(QueryParameters queryParameters, CancellationToken cancellationToken);
        Task<int> GetTotalCount(CancellationToken cancellationToken);
        Task<bool> TryDecrementBalanceAsync(int id, decimal amount, CancellationToken cancellationToken);
    }
}
