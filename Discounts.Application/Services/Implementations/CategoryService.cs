using Discounts.Application.Exceptions.Category;
using Discounts.Application.Models.Category;
using Discounts.Application.Models.Pagination;
using Discounts.Application.Repositories;
using Discounts.Application.Services.Abstractions;
using Discounts.Domain.Entities;
using Mapster;
using Microsoft.Extensions.Caching.Memory;

namespace Discounts.Application.Services.Implementations
{
    public class CategoryService : ICategoryService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICategoryRepository _categoryRepository;
        private readonly IMemoryCache _memoryCache;
        private const string CategoriesCacheKey = "all_categories";

        public CategoryService(IUnitOfWork unitOfWork,ICategoryRepository categoryRepository,IMemoryCache memoryCache)
        {
            _unitOfWork = unitOfWork;
            _categoryRepository = categoryRepository;
            _memoryCache = memoryCache;
        }

        public async Task<IEnumerable<CategoryDTO>> GetCategoriesAsync(CancellationToken cancellationToken)
        {
            if (_memoryCache.TryGetValue(CategoriesCacheKey, out List<CategoryDTO>? cachedCategories) && cachedCategories is not null)
            {
                return cachedCategories;
            }

            var result = await _categoryRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
            var mapped = result.Adapt<List<CategoryDTO>>();

            _memoryCache.Set(CategoriesCacheKey, mapped);

            return mapped;
        }

        public async Task<int> CountCategories(CancellationToken cancellationToken)
        {
            var result = await _categoryRepository.GetTotalCount(cancellationToken).ConfigureAwait(false);

            return result;
        }
        public async Task<PaginatedResult<CategoryDTO>> GetCategoriesWithSearchPaginatedAsync(QueryParameters queryParameters, CancellationToken cancellationToken)
        {
            var result = await _categoryRepository.GetCategoriesWithSearchPaginatedAsync(queryParameters, cancellationToken).ConfigureAwait(false);

            return result.Adapt<PaginatedResult<CategoryDTO>>();
        }

        public async Task<CategoryDTO> GetCategoryAsync(int id,CancellationToken cancellationToken)
        {
            var result = await _categoryRepository.GetByIdAsync(cancellationToken,id).ConfigureAwait(false);
            if(result == null)
            {
                throw new CategoryNotFoundException(id);
            }

            return result.Adapt<CategoryDTO>();
        }

        public async Task DeleteCategoryAsync(int id,CancellationToken cancellationToken)
        {
            var entity = await _categoryRepository.GetByIdAsync(cancellationToken,id).ConfigureAwait(false);
            if(entity == null)
            {
                throw new CategoryNotFoundException(id);
            }

            _categoryRepository.Delete(entity);
            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            _memoryCache.Remove(CategoriesCacheKey);
        }

        public async Task<CategoryDTO> CreateCategoryAsync(CreateCategoryRequestModel model,CancellationToken cancellationToken)
        {
            var nameExists = await _categoryRepository.ExistsAsync(x => x.Name == model.Name, cancellationToken).ConfigureAwait(false);
            if (nameExists)
            {
                throw new CategoryNotUniqueException(model.Name);
            }

            var categoryEntity = model.Adapt<Category>();

            await _categoryRepository.AddAsync(categoryEntity,cancellationToken).ConfigureAwait(false);
            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            _memoryCache.Remove(CategoriesCacheKey);
            return categoryEntity.Adapt<CategoryDTO>();
        }

        public async Task<CategoryDTO> UpdateCategoryAsync(int id,UpdateCategoryRequestModel model, CancellationToken cancellationToken)
        {
            var categoryEntity = await _categoryRepository.GetByIdAsync(cancellationToken, id).ConfigureAwait(false);

            if (categoryEntity == null)
            {
                throw new CategoryNotFoundException(id);
            }

            if(model.Name != categoryEntity.Name)
            {
                var existCheck = await _categoryRepository.ExistsAsync(x => x.Name == model.Name,cancellationToken).ConfigureAwait(false);
                if (existCheck)
                {
                    throw new CategoryNotUniqueException(model.Name);
                }
            }

            categoryEntity.Name = model.Name;
            categoryEntity.LogoUrl = model.LogoUrl;

            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            _memoryCache.Remove(CategoriesCacheKey);
            return categoryEntity.Adapt<CategoryDTO>();
        }
    }
}
