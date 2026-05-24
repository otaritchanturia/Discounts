using System.Linq.Expressions;
using Discounts.Application.Exceptions.Category;
using Discounts.Application.Models.Category;
using Discounts.Application.Models.Pagination;
using Discounts.Application.Repositories;
using Discounts.Application.Services.Implementations;
using Discounts.Domain.Entities;
using Microsoft.Extensions.Caching.Memory;
using Moq;

namespace Discounts.Tests
{
    public class CategoryServiceTests
    {
        private readonly Mock<IUnitOfWork> _mockUnitOfWork;
        private readonly Mock<ICategoryRepository> _mockCategoryRepository;
        private readonly CategoryService _categoryService;
        private readonly IMemoryCache _memoryCache;
        private const string CategoriesCacheKey = "all_categories";

        public CategoryServiceTests()
        {
            _mockUnitOfWork = new Mock<IUnitOfWork>();
            _mockCategoryRepository = new Mock<ICategoryRepository>();
            _memoryCache = new MemoryCache(new MemoryCacheOptions());

            _categoryService = new CategoryService(_mockUnitOfWork.Object, _mockCategoryRepository.Object, _memoryCache);
        }

        [Fact]
        public async Task GetCategoriesAsync_WhenCacheEmpty_StoresInCacheAndReturnsMapped()
        {
            // Arrange
            var categories = new List<Category>
            {
                new Category { Id = 1, Name = "Food", LogoUrl = "a" },
                new Category { Id = 2, Name = "Tech", LogoUrl = "b" },
            };

            _mockCategoryRepository
                .Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(categories);

            // Act
            var result = (await _categoryService.GetCategoriesAsync(CancellationToken.None).ConfigureAwait(true)).ToList();

            // Assert
            _mockCategoryRepository.Verify(r => r.GetAllAsync(It.IsAny<CancellationToken>()), Times.Once);

            Assert.Equal(2, result.Count);
            Assert.Equal(1, result[0].Id);
            Assert.Equal("Food", result[0].Name);
            Assert.Equal("a", result[0].LogoUrl);

            Assert.True(_memoryCache.TryGetValue(CategoriesCacheKey, out List<CategoryDTO>? cached));
            Assert.NotNull(cached);
            Assert.Equal(2, cached!.Count);
            Assert.Equal(1, cached[0].Id);
        }

        [Fact]
        public async Task GetCategoriesAsync_WhenCacheHit_DoesNotCallRepository_AndReturnsCached()
        {
            // Arrange
            var cachedCategories = new List<CategoryDTO>
            {
                new CategoryDTO { Id = 10, Name = "Cached", LogoUrl = "x" }
            };

            _memoryCache.Set(CategoriesCacheKey, cachedCategories);

            // Act
            var result = (await _categoryService.GetCategoriesAsync(CancellationToken.None).ConfigureAwait(true)).ToList();

            // Assert
            _mockCategoryRepository.Verify(r => r.GetAllAsync(It.IsAny<CancellationToken>()), Times.Never);

            Assert.Single(result);
            Assert.Equal(10, result[0].Id);
            Assert.Equal("Cached", result[0].Name);
        }

        [Fact]
        public async Task CountCategories_WhenCategoriesExist_ReturnsCount()
        {
            // Arrange
            _mockCategoryRepository
                .Setup(r => r.GetTotalCount(It.IsAny<CancellationToken>()))
                .ReturnsAsync(5);

            // Act
            var result = await _categoryService.CountCategories(CancellationToken.None).ConfigureAwait(true);

            // Assert
            Assert.Equal(5, result);

            _mockCategoryRepository.Verify(x => x.GetTotalCount(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetCategoriesWithSearchPaginatedAsync_ReturnsPaginatedResult()
        {
            // Arrange
            var queryParameters = new QueryParameters
            {
                Page = 2,
                PageSize = 3,
                Search = "F"
            };

            var repoResult = new PaginatedResult<Category>
            {
                Items = new List<Category>
                {
                    new Category { Id = 4, Name = "Food" },
                    new Category { Id = 5, Name = "Fun" },
                    new Category { Id = 6, Name = "Football" }
                },
                Page = queryParameters.Page,
                PageSize = queryParameters.PageSize,
                TotalCount = 10,
                CurrentItems = 3
            };

            _mockCategoryRepository
                .Setup(r => r.GetCategoriesWithSearchPaginatedAsync(
                    It.Is<QueryParameters>(x => x.Page == queryParameters.Page && x.PageSize == queryParameters.PageSize && x.Search == queryParameters.Search),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(repoResult);

            // Act
            var result = await _categoryService.GetCategoriesWithSearchPaginatedAsync(queryParameters, CancellationToken.None).ConfigureAwait(true);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(queryParameters.Page, result.Page);
            Assert.Equal(queryParameters.PageSize, result.PageSize);
            Assert.Equal(10, result.TotalCount);

            var items = result.Items.ToList();
            Assert.Equal(3, items.Count);
            Assert.Contains(items, x => x.Id == 4 && x.Name == "Food");
            Assert.Contains(items, x => x.Id == 5 && x.Name == "Fun");
            Assert.Contains(items, x => x.Id == 6 && x.Name == "Football");

            _mockCategoryRepository.Verify(r => r.GetCategoriesWithSearchPaginatedAsync(
                It.Is<QueryParameters>(x => x.Page == queryParameters.Page && x.PageSize == queryParameters.PageSize && x.Search == queryParameters.Search),
                It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetCategoryAsync_WhenExists_ReturnsCategoryDto()
        {
            // Arrange
            var id = 300;
            var entity = new Category { Id = id, Name = "Wine" };

            _mockCategoryRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id))
                .ReturnsAsync(entity);

            // Act
            var result = await _categoryService.GetCategoryAsync(id, CancellationToken.None).ConfigureAwait(true);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(id, result.Id);
            Assert.Equal("Wine", result.Name);

            _mockCategoryRepository
                .Verify(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetCategoryAsync_WhenDoesNotExist_ThrowsCategoryNotFoundException()
        {
            // Arrange
            var id = 300;

            _mockCategoryRepository
                .Setup(r => r.GetByIdAsync(It.IsAny<CancellationToken>(), id))
                .ReturnsAsync((Category?)null);

            // Act + Assert
            await Assert.ThrowsAsync<CategoryNotFoundException>(
             () => _categoryService.GetCategoryAsync(id, CancellationToken.None)).ConfigureAwait(true);

            _mockCategoryRepository.Verify(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task DeleteCategoryAsync_WhenExists_DeletesAndSaves()
        {
            // Arrange
            var id = 3;
            var entity = new Category { Id = id, Name = "Food" };

            _mockCategoryRepository
                .Setup(r => r.GetByIdAsync(It.IsAny<CancellationToken>(), id))
                .ReturnsAsync(entity);

            _mockCategoryRepository
                .Setup(r => r.Delete(It.Is<Category>(c => c.Id == id)));

            _mockUnitOfWork
                .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            // Act
            await _categoryService.DeleteCategoryAsync(id, CancellationToken.None).ConfigureAwait(true);

            // Assert
            _mockCategoryRepository.Verify(r => r.GetByIdAsync(It.IsAny<CancellationToken>(), id), Times.Once);
            _mockCategoryRepository.Verify(r => r.Delete(It.Is<Category>(c => c.Id == id)), Times.Once);
            _mockUnitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task DeleteCategoryAsync_WhenMissing_ThrowsCategoryNotFound()
        {
            // Arrange
            var id = 300;

            _mockCategoryRepository
                .Setup(r => r.GetByIdAsync(It.IsAny<CancellationToken>(), id))
                .ReturnsAsync((Category?)null);

            // Act + Assert
            await Assert.ThrowsAsync<CategoryNotFoundException>(
                () => _categoryService.DeleteCategoryAsync(id, CancellationToken.None)).ConfigureAwait(true);

            _mockCategoryRepository.Verify(r => r.GetByIdAsync(It.IsAny<CancellationToken>(), id), Times.Once);
            _mockUnitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CreateCategoryAsync_WhenCreated_ReturnsCategoryDto()
        {
            // Arrange
            var model = new CreateCategoryRequestModel { Name = "Food" };

            _mockCategoryRepository
                .Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<Category, bool>>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            _mockCategoryRepository
                .Setup(r => r.AddAsync(It.IsAny<Category>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Category category, CancellationToken _) =>
                {
                    category.Id = 300;
                    return category;
                });

            _mockUnitOfWork
                .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            // Act
            var result = await _categoryService.CreateCategoryAsync(model, CancellationToken.None).ConfigureAwait(true);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(300, result.Id);
            Assert.Equal("Food", result.Name);

            _mockCategoryRepository.Verify(
                x => x.ExistsAsync(It.IsAny<Expression<Func<Category, bool>>>(), It.IsAny<CancellationToken>()),
                Times.Once);

            _mockCategoryRepository.Verify(
                x => x.AddAsync(It.Is<Category>(c => c.Name == "Food"), It.IsAny<CancellationToken>()),
                Times.Once);

            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task CreateCategoryAsync_WhenNameNotUnique_ThrowsNotUniqueException()
        {
            // Arrange
            var model = new CreateCategoryRequestModel { Name = "Food" };

            _mockCategoryRepository
                .Setup(x => x.ExistsAsync(It.IsAny<Expression<Func<Category, bool>>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            // Act + Assert
            await Assert.ThrowsAsync<CategoryNotUniqueException>(
                () => _categoryService.CreateCategoryAsync(model, CancellationToken.None)).ConfigureAwait(true);

            _mockCategoryRepository.Verify(
                x => x.ExistsAsync(It.IsAny<Expression<Func<Category, bool>>>(), It.IsAny<CancellationToken>()),
                Times.Once);
            _mockUnitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task UpdateCategoryAsync_WhenNameChangedAndIsUnique_UpdatesCategoryAndSaves()
        {
            // Arrange
            var id = 10;
            var categoryEntity = new Category { Id = id, Name = "Food", LogoUrl = "Suratebi.GE/ChemiSurati.png" };

            var model = new UpdateCategoryRequestModel
            {
                Name = "Technology",
                LogoUrl = "Suratebi.ge/ChemiDzveliSurati.png"
            };

            _mockCategoryRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id))
                .ReturnsAsync(categoryEntity);

            _mockCategoryRepository
                .Setup(x => x.ExistsAsync(It.IsAny<Expression<Func<Category, bool>>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            _mockUnitOfWork
                .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            // Act
            var result = await _categoryService.UpdateCategoryAsync(id, model, CancellationToken.None).ConfigureAwait(true);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(model.Name, result.Name);
            Assert.Equal(model.LogoUrl, result.LogoUrl);

            Assert.Equal(model.Name, categoryEntity.Name);
            Assert.Equal(model.LogoUrl, categoryEntity.LogoUrl);

            Assert.Equal(id, result.Id);

            _mockCategoryRepository.Verify(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id), Times.Once);
            _mockCategoryRepository.Verify(x => x.ExistsAsync(It.IsAny<Expression<Func<Category, bool>>>(), It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task UpdateCategoryAsync_WhenNameUnchanged_UpdatesCategoryAndSaves()
        {
            // Arrange
            var id = 10;
            var categoryEntity = new Category { Id = id, Name = "Food", LogoUrl = "Suratebi.GE/ChemiSurati.png" };

            var model = new UpdateCategoryRequestModel
            {
                Name = "Food",
                LogoUrl = "Suratebi.ge/ChemiDzveliSurati.png"
            };

            _mockCategoryRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id))
                .ReturnsAsync(categoryEntity);

            _mockUnitOfWork
                .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            // Act
            var result = await _categoryService.UpdateCategoryAsync(id, model, CancellationToken.None).ConfigureAwait(true);

            // Assert
            Assert.Equal(id, result.Id);

            Assert.Equal(model.Name, result.Name);
            Assert.Equal(model.LogoUrl,result.LogoUrl);

            Assert.Equal(model.Name, categoryEntity.Name);
            Assert.Equal(model.LogoUrl, categoryEntity.LogoUrl);

            _mockCategoryRepository.Verify(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockCategoryRepository.Verify(
                x => x.ExistsAsync(It.IsAny<Expression<Func<Category, bool>>>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task UpdateCategoryAsync_WhenCategoryDoesNotExist_ThrowsCategoryNotFoundException()
        {
            // Arrange
            var id = 10;

            var model = new UpdateCategoryRequestModel
            {
                Name = "Technology",
                LogoUrl = "Suratebi.ge/ChemiDzveliSurati.png"
            };

            _mockCategoryRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id))
                .ReturnsAsync((Category?)null);

            // Act + Assert
            await Assert.ThrowsAsync<CategoryNotFoundException>(
                () => _categoryService.UpdateCategoryAsync(id, model, CancellationToken.None)).ConfigureAwait(true);

            _mockCategoryRepository.Verify(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task UpdateCategoryAsync_WhenNameChangedAndNotUnique_ThrowsNotUniqueException()
        {
            // Arrange
            var id = 10;
            var categoryEntity = new Category { Id = id, Name = "Food", LogoUrl = "Suratebi.GE/ChemiSurati.png" };

            var model = new UpdateCategoryRequestModel
            {
                Name = "Technology",
                LogoUrl = "Suratebi.ge/ChemiDzveliSurati.png"
            };

            _mockCategoryRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id))
                .ReturnsAsync(categoryEntity);

            _mockCategoryRepository
                .Setup(x => x.ExistsAsync(It.IsAny<Expression<Func<Category, bool>>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            // Act + Assert
            await Assert.ThrowsAsync<CategoryNotUniqueException>(
                () => _categoryService.UpdateCategoryAsync(id, model, CancellationToken.None)).ConfigureAwait(true);

            _mockCategoryRepository.Verify(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id), Times.Once);
            _mockCategoryRepository.Verify(
                x => x.ExistsAsync(It.IsAny<Expression<Func<Category, bool>>>(), It.IsAny<CancellationToken>()),
                Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }
    }
}
