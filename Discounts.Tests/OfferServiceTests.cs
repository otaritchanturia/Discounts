using System.Linq.Expressions;
using Discounts.Application.Exceptions;
using Discounts.Application.Exceptions.Category;
using Discounts.Application.Exceptions.Offer;
using Discounts.Application.Models.Offer;
using Discounts.Application.Models.Pagination;
using Discounts.Application.Repositories;
using Discounts.Application.Services.Abstractions;
using Discounts.Application.Services.Implementations;
using Discounts.Domain.Entities;
using Discounts.Domain.Enums;
using Moq;

namespace Discounts.Tests
{
    public class OfferServiceTests
    {
        private readonly Mock<IUnitOfWork> _mockUnitOfWork;
        private readonly Mock<IGlobalSettingsService> _mockGlobalSettingsService;
        private readonly Mock<IOfferRepository> _mockOfferRepository;
        private readonly Mock<ICategoryRepository> _mockCategoryRepository;
        private readonly Mock<IUserRepository<Merchant>> _mockMerchantRepository;
        private readonly Mock<IClock> _mockClock;

        private readonly OfferService _offerService;

        public OfferServiceTests()
        {
            _mockUnitOfWork = new Mock<IUnitOfWork>();
            _mockGlobalSettingsService = new Mock<IGlobalSettingsService>();
            _mockOfferRepository = new Mock<IOfferRepository>();
            _mockCategoryRepository = new Mock<ICategoryRepository>();
            _mockMerchantRepository = new Mock<IUserRepository<Merchant>>();
            _mockClock = new Mock<IClock>();

            _offerService = new OfferService(
                _mockUnitOfWork.Object,
                _mockGlobalSettingsService.Object,
                _mockOfferRepository.Object,
                _mockCategoryRepository.Object,
                _mockMerchantRepository.Object,
                _mockClock.Object
            );
        }

        [Fact]
        public async Task GetAllOfferWithDetailsAsync_WhenOffersExist_ReturnsPaginatedResult()
        {
            // Arrange
            var cancellationToken = CancellationToken.None;
            var query = new QueryParameters { Page = 1, PageSize = 10 };

            var offers = new List<Offer>
            {
                new Offer
                {
                    Id = 1,
                    MerchantId = 7,
                    Title = "Wine Offer",
                    ImageUrl = "img",
                    OriginalPrice = 100,
                    DiscountedPrice = 80,
                    Quantity = 5,
                    StartDate = new DateTime(2026, 1, 1),
                    EndDate = new DateTime(2026, 2, 1),
                    Status = OfferStatus.Approved,
                    CreatedAt = new DateTime(2026, 1, 1),
                    UpdatedAt = new DateTime(2026, 1, 2),
                    Merchant = new Merchant { Id = 7 }
                }
            };

            var repoResult = new PaginatedResult<Offer>
            {
                Items = offers,
                TotalCount = 1,
                Page = query.Page,
                PageSize = query.PageSize
            };

            _mockOfferRepository
                .Setup(x => x.GetByConditionPaginatedOffersAsync(
                    It.IsAny<Expression<Func<Offer, bool>>>(),
                    query,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(repoResult);

            // Act
            var result = await _offerService.GetAllOfferWithDetailsAsync(query, cancellationToken).ConfigureAwait(true);

            // Assert
            _mockOfferRepository.Verify(x => x.GetByConditionPaginatedOffersAsync(
                It.IsAny<Expression<Func<Offer, bool>>>(),
                query,
                It.IsAny<CancellationToken>()), Times.Once);

            Assert.Equal(1, result.TotalCount);
            Assert.Single(result.Items);

            var dto = result.Items.First();
            Assert.Equal(1, dto.Id);
            Assert.Equal(7, dto.MerchantId);
            Assert.Equal("Wine Offer", dto.Title);

            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetOffersWithStatusWithSearchPaginatedAsync_WhenOffersExist_ReturnsPaginatedResult()
        {
            // Arrange
            var cancellationToken = CancellationToken.None;
            var query = new QueryParameters { Page = 2, PageSize = 5 };
            var categoryIds = new List<int> { 1, 3, 7 };
            var status = OfferStatus.Approved;

            var repoResult = new PaginatedResult<Offer>
            {
                Items = new List<Offer>
                {
                    new Offer
                    {
                        Id = 11,
                        MerchantId = 99,
                        Title = "Approved Offer",
                        ImageUrl = "img",
                        OriginalPrice = 50,
                        DiscountedPrice = 25,
                        Quantity = 10,
                        StartDate = new DateTime(2026, 1, 1),
                        EndDate = new DateTime(2026, 12, 31),
                        Status = status,
                        CreatedAt = new DateTime(2026, 1, 1),
                        UpdatedAt = new DateTime(2026, 1, 2),
                        Merchant = new Merchant { Id = 99 }
                    }
                },
                TotalCount = 123,
                Page = query.Page,
                PageSize = query.PageSize
            };

            _mockOfferRepository
                .Setup(x => x.GetOffersByStatusWithSearchPaginatedAsync(
                    It.IsAny<QueryParameters>(),
                    It.IsAny<int>(),
                    It.IsAny<int>(),
                    It.IsAny<bool>(),
                    It.IsAny<OfferStatus>(),
                    It.IsAny<List<int>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(repoResult);

            // Act
            var result = await _offerService.GetOffersWithStatusWithSearchPaginatedAsync(query,categoryIds,0,1000, status,true, cancellationToken).ConfigureAwait(true);

            // Assert
            _mockOfferRepository.Verify(x => x.GetOffersByStatusWithSearchPaginatedAsync(
                query,
                0,1000,true,
                status,
                categoryIds,
                It.IsAny<CancellationToken>()), Times.Once);

            Assert.Equal(123, result.TotalCount);
            Assert.Single(result.Items);

            var dto = result.Items.First();
            Assert.Equal(11, dto.Id);
            Assert.Equal(99, dto.MerchantId);
            Assert.Equal(OfferStatus.Approved, dto.Status);

            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetOffersByMerchantIdWithSearchSortingWithDetailsPaginatedAsync_WhenOffersExist_ReturnsPaginatedResult()
        {
            // Arrange
            var cancellationToken = CancellationToken.None;
            var merchantId = 500;
            var query = new QueryParameters { Page = 1, PageSize = 10 };

            var repoResult = new PaginatedResult<Offer>
            {
                Items = new List<Offer>
                {
                    new Offer
                    {
                        Id = 5,
                        MerchantId = merchantId,
                        Title = "Merchant Offer",
                        ImageUrl = "img",
                        OriginalPrice = 200,
                        DiscountedPrice = 150,
                        Quantity = 3,
                        StartDate = new DateTime(2026, 1, 1),
                        EndDate = new DateTime(2026, 2, 1),
                        Status = OfferStatus.Approved,
                        CreatedAt = new DateTime(2026, 1, 1),
                        Merchant = new Merchant { Id = merchantId }
                    }
                },
                TotalCount = 1,
                Page = query.Page,
                PageSize = query.PageSize
            };

            _mockOfferRepository
                .Setup(x => x.GetByConditionPaginatedOffersAsync(
                    It.IsAny<Expression<Func<Offer, bool>>>(),
                    query,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(repoResult);

            // Act
            var result = await _offerService.GetOffersByMerchantIdWithSearchSortingWithDetailsPaginatedAsync(merchantId, query, cancellationToken).ConfigureAwait(true);

            // Assert
            _mockOfferRepository.Verify(x => x.GetByConditionPaginatedOffersAsync(
                It.IsAny<Expression<Func<Offer, bool>>>(),
                query,
                It.IsAny<CancellationToken>()), Times.Once);

            Assert.Equal(1, result.TotalCount);
            Assert.Single(result.Items);
            Assert.Equal(merchantId, result.Items.First().MerchantId);

            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetPendingOffersPaginatedAsync_WhenOffersExist_ReturnsPaginatedResult()
        {
            // Arrange
            var cancellationToken = CancellationToken.None;
            var query = new QueryParameters { Page = 1, PageSize = 10 };

            var repoResult = new PaginatedResult<Offer>
            {
                Items = new List<Offer>
                {
                    new Offer
                    {
                        Id = 1,
                        MerchantId = 7,
                        Title = "Pending Offer",
                        ImageUrl = "img",
                        Status = OfferStatus.Pending,
                        CreatedAt = new DateTime(2026, 1, 1),
                        Merchant = new Merchant { Id = 7 }
                    }
                },
                TotalCount = 1,
                Page = query.Page,
                PageSize = query.PageSize
            };

            _mockOfferRepository
                .Setup(x => x.GetByConditionPaginatedOffersAsync(
                    It.IsAny<Expression<Func<Offer, bool>>>(),
                    query,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(repoResult);

            // Act
            var result = await _offerService.GetPendingOffersPaginatedAsync(query, cancellationToken).ConfigureAwait(true);

            // Assert
            _mockOfferRepository.Verify(x => x.GetByConditionPaginatedOffersAsync(
                It.IsAny<Expression<Func<Offer, bool>>>(),
                query,
                It.IsAny<CancellationToken>()), Times.Once);

            Assert.Equal(1, result.TotalCount);
            Assert.Single(result.Items);
            Assert.Equal(OfferStatus.Pending, result.Items.First().Status);

            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CountOffers_WhenUsed_ReturnsCount()
        {
            // Arrange
            var cancellationToken = CancellationToken.None;

            _mockOfferRepository
                .Setup(x => x.GetTotalCount(It.IsAny<CancellationToken>()))
                .ReturnsAsync(55);

            // Act
            var result = await _offerService.CountOffers(cancellationToken).ConfigureAwait(true);

            // Assert
            Assert.Equal(55, result);
            _mockOfferRepository.Verify(x => x.GetTotalCount(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetOfferWithDetailsAsync_WhenOfferExists_ReturnsOfferDto()
        {
            // Arrange
            var cancellationToken = CancellationToken.None;
            var id = 10;

            var offer = new Offer
            {
                Id = id,
                MerchantId = 7,
                Title = "Offer",
                ImageUrl = "img",
                Status = OfferStatus.Approved,
                CreatedAt = new DateTime(2026, 1, 1),
                Merchant = new Merchant { Id = 7 }
            };

            _mockOfferRepository
                .Setup(x => x.GetWithDetailsAsync(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(offer);

            // Act
            var result = await _offerService.GetOfferWithDetailsAsync(id, cancellationToken).ConfigureAwait(true);

            // Assert
            Assert.Equal(id, result.Id);
            Assert.Equal(7, result.MerchantId);

            _mockOfferRepository.Verify(x => x.GetWithDetailsAsync(id, It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetOfferWithDetailsAsync_WhenOfferDoesNotExist_ThrowsOfferNotFoundException()
        {
            // Arrange
            var cancellationToken = CancellationToken.None;
            var id = 99;

            _mockOfferRepository
                .Setup(x => x.GetWithDetailsAsync(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Offer?)null);

            // Act + Assert
            await Assert.ThrowsAsync<OfferNotFoundException>(() =>
                _offerService.GetOfferWithDetailsAsync(id, cancellationToken)).ConfigureAwait(true);

            _mockOfferRepository.Verify(x => x.GetWithDetailsAsync(id, It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task DeleteOfferAsync_WhenOfferNotFound_ThrowsOfferNotFoundException()
        {
            // Arrange
            var cancellationToken = CancellationToken.None;
            var id = 999;

            _mockOfferRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id))
                .ReturnsAsync((Offer?)null);

            // Act + Assert
            await Assert.ThrowsAsync<OfferNotFoundException>(() =>
                _offerService.DeleteOfferAsync(id, cancellationToken)).ConfigureAwait(true);

            _mockOfferRepository.Verify(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id), Times.Once);
            _mockOfferRepository.Verify(x => x.Delete(It.IsAny<Offer>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task DeleteOfferAsync_WhenOfferIsApproved_ThrowsOfferEditWindowExpiredException()
        {
            // Arrange
            var cancellationToken = CancellationToken.None;
            var id = 11;

            var offer = new Offer
            {
                Id = id,
                Status = OfferStatus.Approved
            };

            _mockOfferRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id))
                .ReturnsAsync(offer);

            // Act + Assert
            await Assert.ThrowsAsync<OfferEditWindowExpiredException>(() =>
                _offerService.DeleteOfferAsync(id, cancellationToken)).ConfigureAwait(true);

            _mockOfferRepository.Verify(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id), Times.Once);
            _mockOfferRepository.Verify(x => x.Delete(It.IsAny<Offer>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task DeleteOfferAsync_WhenOfferPending_DeletesAndSaves()
        {
            // Arrange
            var cancellationToken = CancellationToken.None;
            var id = 5;

            var offer = new Offer
            {
                Id = id,
                Status = OfferStatus.Pending
            };

            _mockOfferRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id))
                .ReturnsAsync(offer);

            _mockUnitOfWork
                .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            // Act
            await _offerService.DeleteOfferAsync(id, cancellationToken).ConfigureAwait(true);

            // Assert
            _mockOfferRepository.Verify(x => x.Delete(offer), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task CreateOfferAsync_WhenMerchantNotFound_ThrowsMerchantNotFoundException()
        {
            // Arrange
            var cancellationToken = CancellationToken.None;
            var merchantId = 100;

            _mockClock.SetupGet(x => x.UtcNow)
                .Returns(new DateTime(2026, 2, 21, 12, 0, 0, DateTimeKind.Utc));

            var model = new CreateOfferRequest
            {
                Title = "New Offer",
                ImageUrl = "img",
                OriginalPrice = 100,
                DiscountedPrice = 80,
                Quantity = 5,
                StartDate = new DateTime(2026, 3, 1),
                EndDate = new DateTime(2026, 3, 10),
                CategoryIds = new List<int> { 1 }
            };

            _mockCategoryRepository
                .Setup(x => x.GetByIdsAsync(model.CategoryIds, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<Category> { new Category { Id = 1, Name = "Food" } });

            _mockMerchantRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), merchantId))
                .ReturnsAsync((Merchant?)null);

            // Act + Assert
            await Assert.ThrowsAsync<MerchantNotFoundException>(() =>
                _offerService.CreateOfferAsync(merchantId, model, It.IsAny<CancellationToken>())).ConfigureAwait(true);

            _mockOfferRepository.Verify(x => x.AddAsync(It.IsAny<Offer>(), It.IsAny<CancellationToken>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CreateOfferAsync_WhenCategoriesMissing_ThrowsCategoryNotFoundException()
        {
            // Arrange
            var cancellationToken = CancellationToken.None;
            var merchantId = 7;

            _mockClock.SetupGet(x => x.UtcNow)
                .Returns(new DateTime(2026, 2, 21, 12, 0, 0, DateTimeKind.Utc));

            var model = new CreateOfferRequest
            {
                Title = "New Offer",
                ImageUrl = "img",
                OriginalPrice = 100,
                DiscountedPrice = 80,
                Quantity = 5,
                StartDate = new DateTime(2026, 3, 1),
                EndDate = new DateTime(2026, 3, 10),
                CategoryIds = new List<int> { 1, 2 }
            };

            _mockCategoryRepository
                .Setup(x => x.GetByIdsAsync(model.CategoryIds, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<Category> { new Category { Id = 1, Name = "Food" } });

            _mockMerchantRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), merchantId))
                .ReturnsAsync(new Merchant { Id = merchantId });

            // Act + Assert
            await Assert.ThrowsAsync<CategoryNotFoundException>(() =>
                _offerService.CreateOfferAsync(merchantId, model, It.IsAny<CancellationToken>())).ConfigureAwait(true);

            _mockOfferRepository.Verify(x => x.AddAsync(It.IsAny<Offer>(), It.IsAny<CancellationToken>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CreateOfferAsync_WhenMerchantExistsAndCategoriesValid_CreatesOfferAndSaves()
        {
            // Arrange
            var cancellationToken = CancellationToken.None;
            var merchantId = 7;

            var now = new DateTime(2026, 2, 21, 12, 0, 0, DateTimeKind.Utc);
            _mockClock.SetupGet(x => x.UtcNow).Returns(now);

            var model = new CreateOfferRequest
            {
                Title = "New Offer",
                Description = "Description",
                ImageUrl = "img",
                OriginalPrice = 100,
                DiscountedPrice = 80,
                Quantity = 5,
                StartDate = new DateTime(2026, 3, 1),
                EndDate = new DateTime(2026, 3, 10),
                CategoryIds = new List<int> { 1, 2 }
            };

            var categories = new List<Category>
            {
                new Category { Id = 1, Name = "Food" },
                new Category { Id = 2, Name = "Technology" }
            };

            _mockCategoryRepository
                .Setup(x => x.GetByIdsAsync(model.CategoryIds, It.IsAny<CancellationToken>()))
                .ReturnsAsync(categories);

            _mockMerchantRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), merchantId))
                .ReturnsAsync(new Merchant { Id = merchantId });

            _mockOfferRepository
                .Setup(x => x.AddAsync(It.IsAny<Offer>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Offer offer, CancellationToken ct) => offer);

            _mockUnitOfWork
                .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            // Act
            var result = await _offerService.CreateOfferAsync(merchantId, model, cancellationToken).ConfigureAwait(true);

            // Assert
            _mockOfferRepository.Verify(x => x.AddAsync(It.IsAny<Offer>(), It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);

            Assert.Equal(merchantId, result.MerchantId);
            Assert.Equal("New Offer", result.Title);

            _mockCategoryRepository.Verify(x => x.GetByIdsAsync(model.CategoryIds, It.IsAny<CancellationToken>()), Times.Once);
            _mockMerchantRepository.Verify(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), merchantId), Times.Once);
        }

        [Fact]
        public async Task UpdateOfferAsync_WhenOfferNotFound_ThrowsOfferNotFoundException()
        {
            // Arrange
            var cancellationToken = CancellationToken.None;
            var id = 10;
            var merchantId = 7;

            _mockOfferRepository
                .Setup(x => x.GetWithDetailsAsync(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Offer?)null);

            var model = new UpdateOfferRequest
            {
                Title = "Updated",
                ImageUrl = "img",
                OriginalPrice = 100,
                DiscountedPrice = 90,
                Quantity = 1,
                StartDate = new DateTime(2026, 3, 1),
                EndDate = new DateTime(2026, 3, 2),
                CategoryIds = new List<int> { 1 }
            };

            // Act + Assert
            await Assert.ThrowsAsync<OfferNotFoundException>(() =>
                _offerService.UpdateOfferAsync(id, merchantId, model, It.IsAny<CancellationToken>())).ConfigureAwait(true);

            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task UpdateOfferAsync_WhenMerchantMismatch_ThrowsOfferAccessDeniedException()
        {
            // Arrange
            var cancellationToken = CancellationToken.None;
            var id = 10;
            var merchantId = 7;

            var offer = new Offer
            {
                Id = id,
                MerchantId = 999,
                Status = OfferStatus.Pending,
                CreatedAt = new DateTime(2026, 2, 21, 10, 0, 0, DateTimeKind.Utc),
                Merchant = new Merchant { Id = 999 }
            };

            _mockOfferRepository
                .Setup(x => x.GetWithDetailsAsync(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(offer);

            var model = new UpdateOfferRequest
            {
                Title = "Updated",
                ImageUrl = "img",
                OriginalPrice = 100,
                DiscountedPrice = 90,
                Quantity = 1,
                StartDate = new DateTime(2026, 3, 1),
                EndDate = new DateTime(2026, 3, 2),
                CategoryIds = new List<int> { 1 }
            };

            // Act + Assert
            await Assert.ThrowsAsync<OfferAccessDeniedException>(() =>
                _offerService.UpdateOfferAsync(id, merchantId, model, It.IsAny<CancellationToken>())).ConfigureAwait(true);

            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task UpdateOfferAsync_WhenEditWindowExpired_ThrowsOfferEditWindowExpiredException()
        {
            // Arrange
            var cancellationToken = CancellationToken.None;
            var id = 10;
            var merchantId = 7;

            var now = new DateTime(2026, 2, 21, 12, 0, 0, DateTimeKind.Utc);
            _mockClock.SetupGet(x => x.UtcNow).Returns(now);

            var offer = new Offer
            {
                Id = id,
                MerchantId = merchantId,
                Status = OfferStatus.Pending,
                CreatedAt = now.AddHours(-10),
                Merchant = new Merchant { Id = merchantId }
            };

            _mockOfferRepository
                .Setup(x => x.GetWithDetailsAsync(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(offer);

            _mockGlobalSettingsService
                .Setup(x => x.GetMerchantEditLimitHoursAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(2);

            var model = new UpdateOfferRequest
            {
                Title = "Updated",
                ImageUrl = "img",
                OriginalPrice = 100,
                DiscountedPrice = 90,
                Quantity = 1,
                StartDate = new DateTime(2026, 3, 1),
                EndDate = new DateTime(2026, 3, 2),
                CategoryIds = new List<int> { 1 }
            };

            // Act + Assert
            await Assert.ThrowsAsync<OfferEditWindowExpiredException>(() =>
                _offerService.UpdateOfferAsync(id, merchantId, model, It.IsAny<CancellationToken>())).ConfigureAwait(true);

            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task UpdateOfferAsync_WhenOfferExpiredOrRejected_ThrowsInvalidOfferException()
        {
            // Arrange
            var cancellationToken = CancellationToken.None;
            var id = 10;
            var merchantId = 7;

            var now = new DateTime(2026, 2, 21, 12, 0, 0, DateTimeKind.Utc);
            _mockClock.SetupGet(x => x.UtcNow).Returns(now);

            var offer = new Offer
            {
                Id = id,
                MerchantId = merchantId,
                Status = OfferStatus.Expired,
                CreatedAt = now,
                Merchant = new Merchant { Id = merchantId }
            };

            _mockOfferRepository
                .Setup(x => x.GetWithDetailsAsync(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(offer);

            _mockGlobalSettingsService
                .Setup(x => x.GetMerchantEditLimitHoursAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(999);

            var model = new UpdateOfferRequest
            {
                Title = "Updated",
                ImageUrl = "img",
                OriginalPrice = 100,
                DiscountedPrice = 90,
                Quantity = 1,
                StartDate = new DateTime(2026, 3, 1),
                EndDate = new DateTime(2026, 3, 2),
                CategoryIds = new List<int> { 1 }
            };

            // Act + Assert
            await Assert.ThrowsAsync<InvalidOfferException>(() =>
                _offerService.UpdateOfferAsync(id, merchantId, model, It.IsAny<CancellationToken>())).ConfigureAwait(true);

            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task UpdateOfferAsync_WhenCategoriesMissing_ThrowsCategoryNotFoundException()
        {
            // Arrange
            var cancellationToken = CancellationToken.None;
            var id = 10;
            var merchantId = 7;

            var now = new DateTime(2026, 2, 21, 12, 0, 0, DateTimeKind.Utc);
            _mockClock.SetupGet(x => x.UtcNow).Returns(now);

            var offer = new Offer
            {
                Id = id,
                MerchantId = merchantId,
                Status = OfferStatus.Pending,
                CreatedAt = now,
                Merchant = new Merchant { Id = merchantId }
            };

            _mockOfferRepository
                .Setup(x => x.GetWithDetailsAsync(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(offer);

            _mockGlobalSettingsService
                .Setup(x => x.GetMerchantEditLimitHoursAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(999);

            var model = new UpdateOfferRequest
            {
                Title = "Updated",
                ImageUrl = "img",
                OriginalPrice = 100,
                DiscountedPrice = 90,
                Quantity = 1,
                StartDate = new DateTime(2026, 3, 1),
                EndDate = new DateTime(2026, 3, 2),
                CategoryIds = new List<int> { 1, 2 }
            };

            _mockCategoryRepository
                .Setup(x => x.GetByIdsAsync(model.CategoryIds, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<Category> { new Category { Id = 1, Name = "Food" } });

            // Act + Assert
            await Assert.ThrowsAsync<CategoryNotFoundException>(() =>
                _offerService.UpdateOfferAsync(id, merchantId, model, It.IsAny<CancellationToken>())).ConfigureAwait(true);

            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task UpdateOfferAsync_WhenValid_UpdatesOfferAndSaves()
        {
            // Arrange
            var cancellationToken = CancellationToken.None;
            var id = 10;
            var merchantId = 7;

            var now = new DateTime(2026, 2, 21, 12, 0, 0, DateTimeKind.Utc);
            _mockClock.SetupGet(x => x.UtcNow).Returns(now);

            var offer = new Offer
            {
                Id = id,
                MerchantId = merchantId,
                Status = OfferStatus.Pending,
                CreatedAt = now.AddHours(-1),
                Title = "Old",
                ImageUrl = "old",
                OriginalPrice = 100,
                DiscountedPrice = 80,
                Quantity = 2,
                StartDate = new DateTime(2026, 3, 1),
                EndDate = new DateTime(2026, 3, 2),
                Merchant = new Merchant { Id = merchantId },
                Categories = new List<Category> { new Category { Id = 1, Name = "Food" } }
            };

            _mockOfferRepository
                .Setup(x => x.GetWithDetailsAsync(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(offer);

            _mockGlobalSettingsService
                .Setup(x => x.GetMerchantEditLimitHoursAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(24);

            var model = new UpdateOfferRequest
            {
                Title = "Updated",
                ImageUrl = "img",
                OriginalPrice = 120,
                DiscountedPrice = 90,
                Quantity = 5,
                StartDate = new DateTime(2026, 3, 5),
                EndDate = new DateTime(2026, 3, 10),
                CategoryIds = new List<int> { 1, 2 }
            };

            var categories = new List<Category>
            {
                new Category { Id = 1, Name = "Food" },
                new Category { Id = 2, Name = "Technology" }
            };

            _mockCategoryRepository
                .Setup(x => x.GetByIdsAsync(model.CategoryIds, It.IsAny<CancellationToken>()))
                .ReturnsAsync(categories);

            _mockUnitOfWork
                .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            // Act
            var result = await _offerService.UpdateOfferAsync(id, merchantId, model, cancellationToken).ConfigureAwait(true);

            // Assert
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);

            Assert.Equal("Updated", offer.Title);
            Assert.Equal("img", offer.ImageUrl);
            Assert.Equal(now, offer.UpdatedAt);
            Assert.Equal(2, offer.Categories.Count);

            Assert.Equal(id, result.Id);
            Assert.Equal(merchantId, result.MerchantId);
        }

        [Fact]
        public async Task CleanExpiredOffers_WhenNoExpiredOffers_ReturnsZeroAndDoesNotSave()
        {
            // Arrange
            var cancellationToken = CancellationToken.None;

            var now = new DateTime(2026, 2, 21, 12, 0, 0, DateTimeKind.Utc);
            _mockClock.SetupGet(x => x.UtcNow).Returns(now);

            _mockOfferRepository
                .Setup(x => x.GetAllTrackedByConditionAsync(
                    It.IsAny<Expression<Func<Offer, bool>>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<Offer>());

            // Act
            var result = await _offerService.CleanExpiredOffers(cancellationToken).ConfigureAwait(true);

            // Assert
            Assert.Equal(0, result);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CleanExpiredOffers_WhenExpiredOffersExist_SetsExpiredAndSavesAndReturnsCount()
        {
            // Arrange
            var cancellationToken = CancellationToken.None;

            var now = new DateTime(2026, 2, 21, 12, 0, 0, DateTimeKind.Utc);
            _mockClock.SetupGet(x => x.UtcNow).Returns(now);

            var expiredOffers = new List<Offer>
            {
                new Offer { Id = 1, Status = OfferStatus.Approved, EndDate = now.AddDays(-1) },
                new Offer { Id = 2, Status = OfferStatus.Approved, EndDate = now }
            };

            _mockOfferRepository
                .Setup(x => x.GetAllTrackedByConditionAsync(
                    It.IsAny<Expression<Func<Offer, bool>>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(expiredOffers);

            _mockUnitOfWork
                .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            // Act
            var result = await _offerService.CleanExpiredOffers(cancellationToken).ConfigureAwait(true);

            // Assert
            Assert.Equal(2, result);
            Assert.All(expiredOffers, x => Assert.Equal(OfferStatus.Expired, x.Status));
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ChangeOfferStatusAsync_WhenOfferNotFound_ThrowsOfferNotFoundException()
        {
            // Arrange
            var cancellationToken = CancellationToken.None;
            var id = 10;

            _mockOfferRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id))
                .ReturnsAsync((Offer?)null);

            // Act + Assert
            await Assert.ThrowsAsync<OfferNotFoundException>(() =>
                _offerService.ChangeOfferStatusAsync(id, OfferStatus.Approved, It.IsAny<CancellationToken>())).ConfigureAwait(true);

            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task ChangeOfferStatusAsync_WhenOfferExists_ChangesStatusAndSaves()
        {
            // Arrange
            var cancellationToken = CancellationToken.None;
            var id = 10;

            var offer = new Offer { Id = id, Status = OfferStatus.Pending };

            _mockOfferRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id))
                .ReturnsAsync(offer);

            _mockUnitOfWork
                .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            // Act
            await _offerService.ChangeOfferStatusAsync(id, OfferStatus.Approved, cancellationToken).ConfigureAwait(true);

            // Assert
            Assert.Equal(OfferStatus.Approved, offer.Status);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task GenerateOfferStatisticsAsync_WhenRepositoryReturnsStats_ReturnsOfferStatisticsDto()
        {
            // Arrange
            var cancellationToken = CancellationToken.None;
            var id = 5;

            var stats = new OfferStatisticsDto
            {
                ActiveCount = 10,
                ExpiredCount = 20,
                ActiveRevenue = 20000,
                ExpiredRevenue = 15000
            };

            _mockOfferRepository
                .Setup(x => x.GenerateOfferStatisticsAsync(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(stats);

            // Act
            var result = await _offerService.GenerateOfferStatisticsAsync(id, cancellationToken).ConfigureAwait(true);

            // Assert
            Assert.Same(stats, result);
            _mockOfferRepository.Verify(x => x.GenerateOfferStatisticsAsync(id, It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }
    }
}
