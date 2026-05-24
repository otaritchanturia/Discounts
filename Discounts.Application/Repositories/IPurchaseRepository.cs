using System.Linq.Expressions;
using Discounts.Application.Models.Pagination;
using Discounts.Domain.Entities;

namespace Discounts.Application.Repositories
{
    public interface IPurchaseRepository
    {
        Task<PaginatedResult<Purchase>> GetAllWithDetailsPaginatedAsync(int page, int pageSize, CancellationToken cancellationToken);
        Task<List<Purchase>> GetByConditionAsync(Expression<Func<Purchase, bool>> expression, CancellationToken cancellationToken);
        void Delete(Purchase entity );
        Task<Purchase> AddAsync(Purchase entity,CancellationToken cancellationToken);
        Purchase Update(Purchase entity);
        ValueTask<Purchase?> GetByIdAsync(CancellationToken cancellationToken, params object[] key);
        Task<Purchase?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken);
        Task<PaginatedResult<Purchase>> GetAllByConditionWithSearchPaginatedAsync(Expression<Func<Purchase, bool>> predicate, QueryParameters queryParameters, CancellationToken cancellationToken);    }
}
