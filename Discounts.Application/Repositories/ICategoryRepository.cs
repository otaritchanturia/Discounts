using System.Linq.Expressions;
using Discounts.Application.Models.Pagination;
using Discounts.Domain.Entities;

namespace Discounts.Application.Repositories
{
    public interface ICategoryRepository
    {
        Task<List<Category>> GetAllAsync(CancellationToken cancellationToken);
        void Delete(Category category);
        Task<Category> AddAsync(Category entity, CancellationToken cancellationToken);
        Category Update(Category entity);
        ValueTask<Category?> GetByIdAsync(CancellationToken cancellationToken, params object[] key);
        Task<bool> ExistsAsync(Expression<Func<Category, bool>> predicate, CancellationToken cancellationToken);
        Task<List<Category>> GetByIdsAsync(List<int> ids, CancellationToken cancellationToken);
        Task<int> GetTotalCount(CancellationToken cancellationToken);
        Task<PaginatedResult<Category>> GetCategoriesWithSearchPaginatedAsync(QueryParameters queryParameters, CancellationToken cancellationToken);
    }
}
