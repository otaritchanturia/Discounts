using Discounts.Application.Models.Category;
using Discounts.Application.Models.Pagination;

namespace Discounts.Application.Services.Abstractions
{
    public interface ICategoryService
    {
        Task<IEnumerable<CategoryDTO>> GetCategoriesAsync(CancellationToken cancellationToken);
        Task<CategoryDTO> GetCategoryAsync(int id, CancellationToken cancellationToken);
        Task<CategoryDTO> CreateCategoryAsync(CreateCategoryRequestModel model, CancellationToken cancellationToken);
        Task DeleteCategoryAsync(int id, CancellationToken cancellationToken);
        Task<CategoryDTO> UpdateCategoryAsync(int id, UpdateCategoryRequestModel model, CancellationToken cancellationToken);
        Task<int> CountCategories(CancellationToken cancellationToken);
        Task<PaginatedResult<CategoryDTO>> GetCategoriesWithSearchPaginatedAsync(QueryParameters queryParameters, CancellationToken cancellationToken);
    }
}
