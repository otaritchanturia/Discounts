using System.Data;
using System.Linq.Expressions;
using Discounts.Application.Exceptions;
using Discounts.Application.Exceptions.Offer;
using Discounts.Application.Exceptions.Purchase;
using Discounts.Application.Exceptions.Reservation;
using Discounts.Application.Models.Pagination;
using Discounts.Application.Models.Purchase;
using Discounts.Application.Repositories;
using Discounts.Application.Services.Abstractions;
using Discounts.Application.Services.Implementations;
using Discounts.Domain.Entities;
using Discounts.Domain.Enums;
using Moq;

namespace Discounts.Tests
{
    public class PurchaseServiceTests
    {
        private readonly Mock<IUnitOfWork> _mockUnitOfWork;
        private readonly Mock<IPurchaseRepository> _mockPurchaseRepository;
        private readonly Mock<IReservationRepository> _mockReservationRepository;
        private readonly Mock<IOfferRepository> _mockOfferRepository;
        private readonly Mock<IUserRepository<Customer>> _mockCustomerRepository;
        private readonly Mock<IUserRepository<Merchant>> _mockMerchantRepository;
        private readonly Mock<IClock> _mockClock;
        private readonly Mock<ICouponCodeGenerator> _mockCouponCodeGenerator;

        private readonly PurchaseService _purchaseService;

        public PurchaseServiceTests()
        {
            _mockUnitOfWork = new Mock<IUnitOfWork>();
            _mockPurchaseRepository = new Mock<IPurchaseRepository>();
            _mockReservationRepository = new Mock<IReservationRepository>();
            _mockOfferRepository = new Mock<IOfferRepository>();
            _mockCustomerRepository = new Mock<IUserRepository<Customer>>();
            _mockMerchantRepository = new Mock<IUserRepository<Merchant>>();
            _mockClock = new Mock<IClock>();
            _mockCouponCodeGenerator = new Mock<ICouponCodeGenerator>();

            _purchaseService = new PurchaseService(
                _mockUnitOfWork.Object,
                _mockPurchaseRepository.Object,
                _mockReservationRepository.Object,
                _mockCustomerRepository.Object,
                _mockMerchantRepository.Object,
                _mockOfferRepository.Object,
                _mockClock.Object,
                _mockCouponCodeGenerator.Object
            );
        }

        [Fact]
        public async Task PurchaseFromReservation_WhenReservationMissing_ThrowsReservationNotFoundException()
        {
            // Arrange
            var reservationId = 10;
            var customerId = 5;

            _mockUnitOfWork
                .Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>()))
                .Returns(Task.CompletedTask);

            _mockReservationRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), reservationId))
                .ReturnsAsync((Reservation?)null);

            // Act + Assert
            await Assert.ThrowsAsync<ReservationNotFoundException>(
                () => _purchaseService.PurchaseFromReservation(reservationId, customerId, CancellationToken.None))
                .ConfigureAwait(true);

            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>()), Times.Once);
            _mockReservationRepository.Verify(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), reservationId), Times.Once);

            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);

            _mockReservationRepository.Verify(x => x.Delete(It.IsAny<Reservation>()), Times.Never);
            _mockPurchaseRepository.Verify(x => x.AddAsync(It.IsAny<Purchase>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task PurchaseFromReservation_WhenCustomerIsNotOwner_ThrowsReservationAccessDeniedException()
        {
            // Arrange
            var reservationId = 10;
            var customerId = 5;

            var reservation = new Reservation
            {
                Id = reservationId,
                CustomerId = 999,
                OfferId = 123,
                Quantity = 2
            };

            _mockUnitOfWork
                .Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>()))
                .Returns(Task.CompletedTask);

            _mockReservationRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), reservationId))
                .ReturnsAsync(reservation);

            // Act + Assert
            await Assert.ThrowsAsync<ReservationAccessDeniedException>(
                () => _purchaseService.PurchaseFromReservation(reservationId, customerId, CancellationToken.None))
                .ConfigureAwait(true);

            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>()), Times.Once);
            _mockReservationRepository.Verify(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), reservationId), Times.Once);

            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);

            _mockReservationRepository.Verify(x => x.Delete(It.IsAny<Reservation>()), Times.Never);
            _mockPurchaseRepository.Verify(x => x.AddAsync(It.IsAny<Purchase>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task PurchaseFromReservation_WhenSuccessful_CreatesPurchaseAndDeletesReservation()
        {
            // Arrange
            var reservationId = 10;
            var customerId = 5;

            var now = new DateTime(2026, 2, 21, 12, 0, 0, DateTimeKind.Utc);
            _mockClock.Setup(x => x.UtcNow).Returns(now);
            _mockCouponCodeGenerator.Setup(x => x.Generate()).Returns("ABC123");

            var reservation = new Reservation
            {
                Id = reservationId,
                CustomerId = customerId,
                OfferId = 7,
                Quantity = 2
            };

            var offer = new Offer
            {
                Id = reservation.OfferId,
                MerchantId = 77,
                Status = OfferStatus.Approved,
                DiscountedPrice = 10m,
                Quantity = 100,
                EndDate = now.AddDays(30)
            };

            var customer = new Customer { Id = customerId, Balance = 100m };
            var merchant = new Merchant { Id = offer.MerchantId, Balance = 0m };

            _mockUnitOfWork.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

            _mockReservationRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), reservationId))
                .ReturnsAsync(reservation);

            _mockOfferRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), offer.Id))
                .ReturnsAsync(offer);

            _mockOfferRepository
                .Setup(x => x.TryDecrementQuantityAsync(offer.Id, reservation.Quantity, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            _mockCustomerRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), customerId))
                .ReturnsAsync(customer);

            _mockCustomerRepository
                .Setup(x => x.TryDecrementBalanceAsync(customerId, 20m, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            _mockMerchantRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), offer.MerchantId))
                .ReturnsAsync(merchant);

            _mockPurchaseRepository
                .Setup(x => x.AddAsync(It.IsAny<Purchase>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Purchase purchase, CancellationToken _) => purchase);

            // Act
            await _purchaseService.PurchaseFromReservation(reservationId, customerId, CancellationToken.None).ConfigureAwait(true);

            // Assert
            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>()), Times.Once);
            _mockReservationRepository.Verify(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), reservationId), Times.Once);

            _mockOfferRepository.Verify(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), offer.Id), Times.Once);
            _mockOfferRepository.Verify(x => x.TryDecrementQuantityAsync(offer.Id, reservation.Quantity, It.IsAny<CancellationToken>()), Times.Once);

            _mockCustomerRepository.Verify(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), customerId), Times.Once);
            _mockCustomerRepository.Verify(x => x.TryDecrementBalanceAsync(customerId, 20m, It.IsAny<CancellationToken>()), Times.Once);

            _mockMerchantRepository.Verify(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), offer.MerchantId), Times.Once);

            _mockPurchaseRepository.Verify(x => x.AddAsync(It.Is<Purchase>(p =>
                p.CustomerId == customerId &&
                p.OfferId == offer.Id &&
                p.Quantity == reservation.Quantity &&
                p.PurchaseTotal == 20m &&
                p.CouponCode == "ABC123" &&
                p.PurchaseDate == now
            ), It.IsAny<CancellationToken>()), Times.Once);

            _mockReservationRepository.Verify(x => x.Delete(It.Is<Reservation>(r => r.Id == reservationId)), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);

            Assert.Equal(80m, customer.Balance);
            Assert.Equal(20m, merchant.Balance);
        }

        [Fact]
        public async Task PurchaseFromReservation_WhenCoreThrows_RollsBackAndRethrowsException()
        {
            // Arrange
            var reservationId = 10;
            var customerId = 5;

            var now = new DateTime(2026, 2, 21, 12, 0, 0, DateTimeKind.Utc);
            _mockClock.Setup(x => x.UtcNow).Returns(now);
            _mockCouponCodeGenerator.Setup(x => x.Generate()).Returns("ABC123");

            var reservation = new Reservation { Id = reservationId, CustomerId = customerId, OfferId = 7, Quantity = 2 };

            _mockUnitOfWork.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

            _mockReservationRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), reservationId))
                .ReturnsAsync(reservation);

            _mockOfferRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), reservation.OfferId))
                .ReturnsAsync((Offer?)null);

            // Act + Assert
            await Assert.ThrowsAsync<OfferNotFoundException>(
                () => _purchaseService.PurchaseFromReservation(reservationId, customerId, CancellationToken.None))
                .ConfigureAwait(true);

            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);

            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);

            _mockReservationRepository.Verify(x => x.Delete(It.IsAny<Reservation>()), Times.Never);
            _mockPurchaseRepository.Verify(x => x.AddAsync(It.IsAny<Purchase>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetPurchasesAsync_ReturnsPaginatedResult()
        {
            // Arrange
            var page = 2;
            var pageSize = 5;

            var repoResult = new PaginatedResult<Purchase>
            {
                Items = new List<Purchase>
                {
                    new Purchase { Id = 1, CustomerId = 10, Quantity = 1, PurchaseTotal = 10m },
                    new Purchase { Id = 2, CustomerId = 11, Quantity = 2, PurchaseTotal = 20m }
                },
                Page = page,
                PageSize = pageSize,
                TotalCount = 50,
                CurrentItems = 2
            };

            _mockPurchaseRepository
                .Setup(x => x.GetAllWithDetailsPaginatedAsync(page, pageSize, It.IsAny<CancellationToken>()))
                .ReturnsAsync(repoResult);

            // Act
            var result = await _purchaseService.GetPurchasesAsync(CancellationToken.None, page, pageSize).ConfigureAwait(true);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(page, result.Page);
            Assert.Equal(pageSize, result.PageSize);
            Assert.Equal(50, result.TotalCount);
            Assert.Equal(2, result.Items.Count());

            _mockPurchaseRepository.Verify(x => x.GetAllWithDetailsPaginatedAsync(page, pageSize, It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetPurchasesByCustomerAsync_ReturnsPaginatedResult()
        {
            // Arrange
            var customerId = 10;
            var query = new QueryParameters { Page = 1, PageSize = 10, Search = "abc" };

            var repoResult = new PaginatedResult<Purchase>
            {
                Items = new List<Purchase>
                {
                    new Purchase { Id = 1, CustomerId = customerId, Quantity = 1, PurchaseTotal = 10m },
                    new Purchase { Id = 2, CustomerId = customerId, Quantity = 2, PurchaseTotal = 20m }
                },
                Page = query.Page,
                PageSize = query.PageSize,
                TotalCount = 2,
                CurrentItems = 2
            };

            _mockPurchaseRepository
                .Setup(x => x.GetAllByConditionWithSearchPaginatedAsync(
                    It.IsAny<Expression<Func<Purchase, bool>>>(),
                    It.Is<QueryParameters>(p => p.Page == query.Page && p.PageSize == query.PageSize && p.Search == query.Search),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(repoResult);

            // Act
            var result = await _purchaseService.GetPurchasesByCustomerAsync(customerId, query, CancellationToken.None).ConfigureAwait(true);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(query.Page, result.Page);
            Assert.Equal(query.PageSize, result.PageSize);
            Assert.Equal(2, result.TotalCount);

            _mockPurchaseRepository.Verify(x => x.GetAllByConditionWithSearchPaginatedAsync(
                It.Is<Expression<Func<Purchase, bool>>>(expr => expr != null),
                It.Is<QueryParameters>(p => p.Page == query.Page && p.PageSize == query.PageSize && p.Search == query.Search),
                It.IsAny<CancellationToken>()), Times.Once);

            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetPurchasesByMerchantWithDetailsAsync_ReturnsPaginatedResult()
        {
            // Arrange
            var merchantId = 77;
            var query = new QueryParameters { Page = 3, PageSize = 4, Search = "x" };

            var repoResult = new PaginatedResult<Purchase>
            {
                Items = new List<Purchase>
                {
                    new Purchase { Id = 1, CustomerId = 10, Quantity = 1, PurchaseTotal = 10m, Offer = new Offer { MerchantId = merchantId } },
                    new Purchase { Id = 2, CustomerId = 11, Quantity = 2, PurchaseTotal = 20m, Offer = new Offer { MerchantId = merchantId } }
                },
                Page = query.Page,
                PageSize = query.PageSize,
                TotalCount = 99,
                CurrentItems = 2
            };

            _mockPurchaseRepository
                .Setup(x => x.GetAllByConditionWithSearchPaginatedAsync(
                    It.IsAny<Expression<Func<Purchase, bool>>>(),
                    It.Is<QueryParameters>(p => p.Page == query.Page && p.PageSize == query.PageSize && p.Search == query.Search),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(repoResult);

            // Act
            var result = await _purchaseService.GetPurchasesByMerchantWithDetailsAsync(merchantId, query, CancellationToken.None).ConfigureAwait(true);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(query.Page, result.Page);
            Assert.Equal(query.PageSize, result.PageSize);
            Assert.Equal(99, result.TotalCount);

            _mockPurchaseRepository.Verify(x => x.GetAllByConditionWithSearchPaginatedAsync(
                It.Is<Expression<Func<Purchase, bool>>>(expr => expr != null),
                It.Is<QueryParameters>(p => p.Page == query.Page && p.PageSize == query.PageSize && p.Search == query.Search),
                It.IsAny<CancellationToken>()), Times.Once);

            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetPurchaseWithDetailsAsync_WhenExists_ReturnsDto()
        {
            // Arrange
            var id = 5;
            var entity = new Purchase { Id = id, CustomerId = 10, Quantity = 2, PurchaseTotal = 20m };

            _mockPurchaseRepository
                .Setup(x => x.GetByIdWithDetailsAsync(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(entity);

            // Act
            var result = await _purchaseService.GetPurchaseWithDetailsAsync(id, CancellationToken.None).ConfigureAwait(true);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(id, result.Id);

            _mockPurchaseRepository.Verify(x => x.GetByIdWithDetailsAsync(id, It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetPurchaseWithDetailsAsync_WhenMissing_ThrowsPurchaseNotFoundException()
        {
            // Arrange
            var id = 5;

            _mockPurchaseRepository
                .Setup(x => x.GetByIdWithDetailsAsync(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Purchase?)null);

            // Act + Assert
            await Assert.ThrowsAsync<PurchaseNotFoundException>(
                () => _purchaseService.GetPurchaseWithDetailsAsync(id, CancellationToken.None))
                .ConfigureAwait(true);

            _mockPurchaseRepository.Verify(x => x.GetByIdWithDetailsAsync(id, It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CreatePurchaseAsync_WhenSuccessful_ReturnsDto()
        {
            // Arrange
            var customerId = 5;
            var now = new DateTime(2026, 2, 21, 12, 0, 0, DateTimeKind.Utc);
            _mockClock.Setup(x => x.UtcNow).Returns(now);
            _mockCouponCodeGenerator.Setup(x => x.Generate()).Returns("ABC123");

            var model = new CreatePurchaseRequest { OfferId = 7, Quantity = 2 };

            var offer = new Offer
            {
                Id = model.OfferId,
                MerchantId = 77,
                Status = OfferStatus.Approved,
                DiscountedPrice = 10m,
                Quantity = 100,
                EndDate = now.AddDays(30)
            };

            var customer = new Customer { Id = customerId, Balance = 100m };
            var merchant = new Merchant { Id = offer.MerchantId, Balance = 0m };

            _mockUnitOfWork.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

            _mockOfferRepository.Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), model.OfferId)).ReturnsAsync(offer);
            _mockOfferRepository.Setup(x => x.TryDecrementQuantityAsync(model.OfferId, model.Quantity, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            _mockCustomerRepository.Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), customerId)).ReturnsAsync(customer);
            _mockCustomerRepository.Setup(x => x.TryDecrementBalanceAsync(customerId, 20m, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            _mockMerchantRepository.Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), offer.MerchantId)).ReturnsAsync(merchant);

            _mockPurchaseRepository
                .Setup(x => x.AddAsync(It.IsAny<Purchase>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Purchase purchase, CancellationToken _) => purchase);

            // Act
            var result = await _purchaseService.CreatePurchaseAsync(model, customerId, CancellationToken.None).ConfigureAwait(true);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(customerId, result.CustomerId);
            Assert.Equal(model.OfferId, result.OfferId);
            Assert.Equal(20m, result.PurchaseTotal);

            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);

            _mockPurchaseRepository.Verify(x => x.AddAsync(It.IsAny<Purchase>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task CreatePurchaseAsync_WhenCoreThrows_RollsBackAndRethrowsException()
        {
            // Arrange
            var customerId = 5;
            var now = new DateTime(2026, 2, 21, 12, 0, 0, DateTimeKind.Utc);
            _mockClock.Setup(x => x.UtcNow).Returns(now);
            _mockCouponCodeGenerator.Setup(x => x.Generate()).Returns("ABC123");

            var model = new CreatePurchaseRequest { OfferId = 7, Quantity = 2 };

            _mockUnitOfWork.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

            _mockOfferRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), model.OfferId))
                .ReturnsAsync((Offer?)null);

            // Act + Assert
            await Assert.ThrowsAsync<OfferNotFoundException>(
                () => _purchaseService.CreatePurchaseAsync(model, customerId, CancellationToken.None))
                .ConfigureAwait(true);

            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);

            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);

            _mockPurchaseRepository.Verify(x => x.AddAsync(It.IsAny<Purchase>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CreatePurchaseAsync_WhenOfferNotApproved_ThrowsOfferNotApprovedException()
        {
            // Arrange
            var customerId = 5;
            var now = new DateTime(2026, 2, 21, 12, 0, 0, DateTimeKind.Utc);
            _mockClock.Setup(x => x.UtcNow).Returns(now);
            _mockCouponCodeGenerator.Setup(x => x.Generate()).Returns("ABC123");

            var model = new CreatePurchaseRequest { OfferId = 7, Quantity = 2 };

            var offer = new Offer
            {
                Id = model.OfferId,
                MerchantId = 77,
                Status = OfferStatus.Pending,
                DiscountedPrice = 10m,
                Quantity = 100,
                EndDate = now.AddDays(30)
            };

            _mockUnitOfWork.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

            _mockOfferRepository.Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), model.OfferId)).ReturnsAsync(offer);

            // Act + Assert
            await Assert.ThrowsAsync<OfferNotApprovedException>(
                () => _purchaseService.CreatePurchaseAsync(model, customerId, CancellationToken.None))
                .ConfigureAwait(true);

            _mockOfferRepository.Verify(x => x.TryDecrementQuantityAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
            _mockCustomerRepository.Verify(x => x.TryDecrementBalanceAsync(It.IsAny<int>(), It.IsAny<decimal>(), It.IsAny<CancellationToken>()), Times.Never);
            _mockPurchaseRepository.Verify(x => x.AddAsync(It.IsAny<Purchase>(), It.IsAny<CancellationToken>()), Times.Never);

            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CreatePurchaseAsync_WhenInsufficientOfferQuantity_ThrowsInsufficientOfferQuantityException()
        {
            // Arrange
            var customerId = 5;
            var now = new DateTime(2026, 2, 21, 12, 0, 0, DateTimeKind.Utc);
            _mockClock.Setup(x => x.UtcNow).Returns(now);
            _mockCouponCodeGenerator.Setup(x => x.Generate()).Returns("ABC123");

            var model = new CreatePurchaseRequest { OfferId = 7, Quantity = 2 };

            var offer = new Offer
            {
                Id = model.OfferId,
                MerchantId = 77,
                Status = OfferStatus.Approved,
                DiscountedPrice = 10m,
                Quantity = 1,
                EndDate = now.AddDays(30)
            };

            _mockUnitOfWork.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

            _mockOfferRepository.Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), model.OfferId)).ReturnsAsync(offer);
            _mockOfferRepository.Setup(x => x.TryDecrementQuantityAsync(model.OfferId, model.Quantity, It.IsAny<CancellationToken>())).ReturnsAsync(false);

            // Act + Assert
            await Assert.ThrowsAsync<InsufficientOfferQuantityException>(
                () => _purchaseService.CreatePurchaseAsync(model, customerId, CancellationToken.None))
                .ConfigureAwait(true);

            _mockOfferRepository.Verify(x => x.TryDecrementQuantityAsync(model.OfferId, model.Quantity, It.IsAny<CancellationToken>()), Times.Once);
            _mockCustomerRepository.Verify(x => x.TryDecrementBalanceAsync(It.IsAny<int>(), It.IsAny<decimal>(), It.IsAny<CancellationToken>()), Times.Never);
            _mockPurchaseRepository.Verify(x => x.AddAsync(It.IsAny<Purchase>(), It.IsAny<CancellationToken>()), Times.Never);

            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CreatePurchaseAsync_WhenCustomerMissing_ThrowsCustomerNotFoundException()
        {
            // Arrange
            var customerId = 5;
            var now = new DateTime(2026, 2, 21, 12, 0, 0, DateTimeKind.Utc);
            _mockClock.Setup(x => x.UtcNow).Returns(now);
            _mockCouponCodeGenerator.Setup(x => x.Generate()).Returns("ABC123");

            var model = new CreatePurchaseRequest { OfferId = 7, Quantity = 2 };

            var offer = new Offer
            {
                Id = model.OfferId,
                MerchantId = 77,
                Status = OfferStatus.Approved,
                DiscountedPrice = 10m,
                Quantity = 100,
                EndDate = now.AddDays(30)
            };

            _mockUnitOfWork.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

            _mockOfferRepository.Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), model.OfferId)).ReturnsAsync(offer);
            _mockOfferRepository.Setup(x => x.TryDecrementQuantityAsync(model.OfferId, model.Quantity, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            _mockCustomerRepository.Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), customerId)).ReturnsAsync((Customer?)null);

            // Act + Assert
            await Assert.ThrowsAsync<CustomerNotFoundException>(
                () => _purchaseService.CreatePurchaseAsync(model, customerId, CancellationToken.None))
                .ConfigureAwait(true);

            _mockCustomerRepository.Verify(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), customerId), Times.Once);
            _mockCustomerRepository.Verify(x => x.TryDecrementBalanceAsync(It.IsAny<int>(), It.IsAny<decimal>(), It.IsAny<CancellationToken>()), Times.Never);
            _mockPurchaseRepository.Verify(x => x.AddAsync(It.IsAny<Purchase>(), It.IsAny<CancellationToken>()), Times.Never);

            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task CreatePurchaseAsync_WhenInsufficientBalance_ThrowsInsufficientBalanceException()
        {
            // Arrange
            var customerId = 5;
            var now = new DateTime(2026, 2, 21, 12, 0, 0, DateTimeKind.Utc);
            _mockClock.Setup(x => x.UtcNow).Returns(now);
            _mockCouponCodeGenerator.Setup(x => x.Generate()).Returns("ABC123");

            var model = new CreatePurchaseRequest { OfferId = 7, Quantity = 2 };

            var offer = new Offer
            {
                Id = model.OfferId,
                MerchantId = 77,
                Status = OfferStatus.Approved,
                DiscountedPrice = 50m,
                Quantity = 100,
                EndDate = now.AddDays(30)
            };

            var customer = new Customer { Id = customerId, Balance = 50m };

            _mockUnitOfWork.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

            _mockOfferRepository.Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), model.OfferId)).ReturnsAsync(offer);
            _mockOfferRepository.Setup(x => x.TryDecrementQuantityAsync(model.OfferId, model.Quantity, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            _mockCustomerRepository.Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), customerId)).ReturnsAsync(customer);
            _mockCustomerRepository.Setup(x => x.TryDecrementBalanceAsync(customerId, 100m, It.IsAny<CancellationToken>())).ReturnsAsync(false);

            // Act + Assert
            await Assert.ThrowsAsync<InsufficientBalanceException>(
                () => _purchaseService.CreatePurchaseAsync(model, customerId, CancellationToken.None))
                .ConfigureAwait(true);

            _mockCustomerRepository.Verify(x => x.TryDecrementBalanceAsync(customerId, 100m, It.IsAny<CancellationToken>()), Times.Once);
            _mockMerchantRepository.Verify(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), It.IsAny<int>()), Times.Never);
            _mockPurchaseRepository.Verify(x => x.AddAsync(It.IsAny<Purchase>(), It.IsAny<CancellationToken>()), Times.Never);

            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task CreatePurchaseAsync_WhenMerchantMissing_ThrowsMerchantNotFoundExceptionk()
        {
            // Arrange
            var customerId = 5;
            var now = new DateTime(2026, 2, 21, 12, 0, 0, DateTimeKind.Utc);
            _mockClock.Setup(x => x.UtcNow).Returns(now);
            _mockCouponCodeGenerator.Setup(x => x.Generate()).Returns("ABC123");

            var model = new CreatePurchaseRequest { OfferId = 7, Quantity = 2 };

            var offer = new Offer
            {
                Id = model.OfferId,
                MerchantId = 77,
                Status = OfferStatus.Approved,
                DiscountedPrice = 10m,
                Quantity = 100,
                EndDate = now.AddDays(30)
            };

            var customer = new Customer { Id = customerId, Balance = 100m };

            _mockUnitOfWork.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

            _mockOfferRepository.Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), model.OfferId)).ReturnsAsync(offer);
            _mockOfferRepository.Setup(x => x.TryDecrementQuantityAsync(model.OfferId, model.Quantity, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            _mockCustomerRepository.Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), customerId)).ReturnsAsync(customer);
            _mockCustomerRepository.Setup(x => x.TryDecrementBalanceAsync(customerId, 20m, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            _mockMerchantRepository.Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), offer.MerchantId)).ReturnsAsync((Merchant?)null);

            // Act + Assert
            await Assert.ThrowsAsync<MerchantNotFoundException>(
                () => _purchaseService.CreatePurchaseAsync(model, customerId, CancellationToken.None))
                .ConfigureAwait(true);

            _mockMerchantRepository.Verify(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), offer.MerchantId), Times.Once);
            _mockPurchaseRepository.Verify(x => x.AddAsync(It.IsAny<Purchase>(), It.IsAny<CancellationToken>()), Times.Never);

            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task DeletePurchaseAsync_WhenPurchaseMissing_ThrowsPurchaseNotFoundException()
        {
            // Arrange
            var id = 10;

            _mockPurchaseRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id))
                .ReturnsAsync((Purchase?)null);

            // Act + Assert
            await Assert.ThrowsAsync<PurchaseNotFoundException>(
                () => _purchaseService.DeletePurchaseAsync(id, CancellationToken.None))
                .ConfigureAwait(true);

            _mockPurchaseRepository.Verify(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task DeletePurchaseAsync_WhenOfferMissing_ThrowsOfferNotFoundException()
        {
            // Arrange
            var id = 10;
            var purchase = new Purchase { Id = id, OfferId = 7, CustomerId = 5, Quantity = 2, PurchaseTotal = 20m };

            _mockPurchaseRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id))
                .ReturnsAsync(purchase);

            _mockOfferRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), purchase.OfferId))
                .ReturnsAsync((Offer?)null);

            // Act + Assert
            await Assert.ThrowsAsync<OfferNotFoundException>(
                () => _purchaseService.DeletePurchaseAsync(id, CancellationToken.None))
                .ConfigureAwait(true);

            _mockPurchaseRepository.Verify(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id), Times.Once);
            _mockOfferRepository.Verify(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), purchase.OfferId), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task DeletePurchaseAsync_WhenOfferExpired_ThrowsOfferNotInStateOfReturnException()
        {
            // Arrange
            var id = 10;
            var now = new DateTime(2026, 2, 21, 12, 0, 0, DateTimeKind.Utc);
            _mockClock.Setup(x => x.UtcNow).Returns(now);

            var purchase = new Purchase { Id = id, OfferId = 7, CustomerId = 5, Quantity = 2, PurchaseTotal = 20m };
            var offer = new Offer { Id = purchase.OfferId, MerchantId = 77, Status = OfferStatus.Expired, EndDate = now.AddDays(30), Quantity = 10 };

            _mockPurchaseRepository.Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id)).ReturnsAsync(purchase);
            _mockOfferRepository.Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), purchase.OfferId)).ReturnsAsync(offer);

            // Act + Assert
            await Assert.ThrowsAsync<OfferNotInStateOfReturnException>(
                () => _purchaseService.DeletePurchaseAsync(id, CancellationToken.None))
                .ConfigureAwait(true);

            _mockPurchaseRepository.Verify(x => x.Delete(It.IsAny<Purchase>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task DeletePurchaseAsync_WhenWithin7Days_ThrowsPurchaseReturnPolicyException()
        {
            // Arrange
            var id = 10;
            var now = new DateTime(2026, 2, 21, 12, 0, 0, DateTimeKind.Utc);
            _mockClock.Setup(x => x.UtcNow).Returns(now);

            var purchase = new Purchase { Id = id, OfferId = 7, CustomerId = 5, Quantity = 2, PurchaseTotal = 20m };
            var offer = new Offer
            {
                Id = purchase.OfferId,
                MerchantId = 77,
                Status = OfferStatus.Approved,
                EndDate = now.AddDays(7),
                Quantity = 10
            };

            _mockPurchaseRepository.Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id)).ReturnsAsync(purchase);
            _mockOfferRepository.Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), purchase.OfferId)).ReturnsAsync(offer);

            // Act + Assert
            await Assert.ThrowsAsync<PurchaseReturnPolicyException>(
                () => _purchaseService.DeletePurchaseAsync(id, CancellationToken.None))
                .ConfigureAwait(true);

            _mockPurchaseRepository.Verify(x => x.Delete(It.IsAny<Purchase>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task DeletePurchaseAsync_WhenCustomerMissing_ThrowsCustomerNotFoundException()
        {
            // Arrange
            var id = 10;
            var now = new DateTime(2026, 2, 21, 12, 0, 0, DateTimeKind.Utc);
            _mockClock.Setup(x => x.UtcNow).Returns(now);

            var purchase = new Purchase { Id = id, OfferId = 7, CustomerId = 5, Quantity = 2, PurchaseTotal = 20m };
            var offer = new Offer
            {
                Id = purchase.OfferId,
                MerchantId = 77,
                Status = OfferStatus.Approved,
                EndDate = now.AddDays(30),
                Quantity = 10
            };

            _mockPurchaseRepository.Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id)).ReturnsAsync(purchase);
            _mockOfferRepository.Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), purchase.OfferId)).ReturnsAsync(offer);

            _mockCustomerRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), purchase.CustomerId))
                .ReturnsAsync((Customer?)null);

            // Act + Assert
            await Assert.ThrowsAsync<CustomerNotFoundException>(
                () => _purchaseService.DeletePurchaseAsync(id, CancellationToken.None))
                .ConfigureAwait(true);

            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
            _mockPurchaseRepository.Verify(x => x.Delete(It.IsAny<Purchase>()), Times.Never);
        }

        [Fact]
        public async Task DeletePurchaseAsync_WhenMerchantMissing_ThrowsMerchantNotFoundException()
        {
            // Arrange
            var id = 10;
            var now = new DateTime(2026, 2, 21, 12, 0, 0, DateTimeKind.Utc);
            _mockClock.Setup(x => x.UtcNow).Returns(now);

            var purchase = new Purchase { Id = id, OfferId = 7, CustomerId = 5, Quantity = 2, PurchaseTotal = 20m };
            var offer = new Offer
            {
                Id = purchase.OfferId,
                MerchantId = 77,
                Status = OfferStatus.Approved,
                EndDate = now.AddDays(30),
                Quantity = 10
            };

            var customer = new Customer { Id = purchase.CustomerId, Balance = 0m };

            _mockPurchaseRepository.Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id)).ReturnsAsync(purchase);
            _mockOfferRepository.Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), purchase.OfferId)).ReturnsAsync(offer);
            _mockCustomerRepository.Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), purchase.CustomerId)).ReturnsAsync(customer);

            _mockMerchantRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), offer.MerchantId))
                .ReturnsAsync((Merchant?)null);

            // Act + Assert
            await Assert.ThrowsAsync<MerchantNotFoundException>(
                () => _purchaseService.DeletePurchaseAsync(id, CancellationToken.None))
                .ConfigureAwait(true);

            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
            _mockPurchaseRepository.Verify(x => x.Delete(It.IsAny<Purchase>()), Times.Never);
        }

        [Fact]
        public async Task DeletePurchaseAsync_WhenDeleteQualifies_DeletesIncrementsOfferQuantity()
        {
            // Arrange
            var id = 10;
            var now = new DateTime(2026, 2, 21, 12, 0, 0, DateTimeKind.Utc);
            _mockClock.Setup(x => x.UtcNow).Returns(now);

            var purchase = new Purchase { Id = id, OfferId = 7, CustomerId = 5, Quantity = 2, PurchaseTotal = 20m };
            var offer = new Offer
            {
                Id = purchase.OfferId,
                MerchantId = 77,
                Status = OfferStatus.Approved,
                EndDate = now.AddDays(30),
                Quantity = 10
            };
            var customer = new Customer { Id = purchase.CustomerId, Balance = 0m };
            var merchant = new Merchant { Id = offer.MerchantId, Balance = 100m };

            _mockPurchaseRepository.Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id)).ReturnsAsync(purchase);
            _mockOfferRepository.Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), purchase.OfferId)).ReturnsAsync(offer);
            _mockCustomerRepository.Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), purchase.CustomerId)).ReturnsAsync(customer);
            _mockMerchantRepository.Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), offer.MerchantId)).ReturnsAsync(merchant);

            _mockUnitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

            // Act
            await _purchaseService.DeletePurchaseAsync(id, CancellationToken.None).ConfigureAwait(true);

            // Assert
            Assert.Equal(80m, merchant.Balance);
            Assert.Equal(20m, customer.Balance);
            Assert.Equal(12, offer.Quantity);

            _mockPurchaseRepository.Verify(x => x.Delete(It.Is<Purchase>(p => p.Id == id)), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }
    }
}
