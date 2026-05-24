using System.Data;
using System.Linq.Expressions;
using Discounts.Application.Exceptions;
using Discounts.Application.Exceptions.Offer;
using Discounts.Application.Exceptions.Reservation;
using Discounts.Application.Models.Pagination;
using Discounts.Application.Models.Reservation;
using Discounts.Application.Repositories;
using Discounts.Application.Services.Abstractions;
using Discounts.Application.Services.Implementations;
using Discounts.Domain.Entities;
using Moq;

namespace Discounts.Tests
{
    public class ReservationServiceTests
    {
        private readonly Mock<IUnitOfWork> _mockUnitOfWork;
        private readonly Mock<IGlobalSettingsService> _mockGlobalSettingsService;
        private readonly Mock<IReservationRepository> _mockReservationRepository;
        private readonly Mock<IOfferRepository> _mockOfferRepository;
        private readonly Mock<IUserRepository<Customer>> _mockCustomerRepository;
        private readonly Mock<IClock> _mockClock;

        private readonly ReservationService _reservationService;

        public ReservationServiceTests()
        {
            _mockUnitOfWork = new Mock<IUnitOfWork>();
            _mockReservationRepository = new Mock<IReservationRepository>();
            _mockOfferRepository = new Mock<IOfferRepository>();
            _mockCustomerRepository = new Mock<IUserRepository<Customer>>();
            _mockClock = new Mock<IClock>();
            _mockGlobalSettingsService = new Mock<IGlobalSettingsService>();

            _reservationService = new ReservationService(
                _mockUnitOfWork.Object,
                _mockGlobalSettingsService.Object,
                _mockReservationRepository.Object,
                _mockOfferRepository.Object,
                _mockCustomerRepository.Object,
                _mockClock.Object
            );
        }

        [Fact]
        public async Task GetReservationsByCustomerPaginatedAsync_ReturnsPaginatedResult()
        {
            // Arrange
            var customerId = 5;
            var page = 2;
            var pageSize = 10;

            var repoResult = new PaginatedResult<Reservation>
            {
                Items = new List<Reservation>
        {
            new Reservation
            {
                Id = 1,
                CustomerId = customerId,
                OfferId = 10,
                Quantity = 2,
                PurchaseTotal = 6,
                ReservedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(30),
                Offer = new Offer(),
                Customer = new Customer()
            }
        },
                TotalCount = 1,
                Page = page,
                PageSize = pageSize,
                CurrentItems = 1
            };

            _mockReservationRepository
                .Setup(x => x.GetReservationsByCustomerPaginatedAsync(customerId, page, pageSize, It.IsAny<CancellationToken>()))
                .ReturnsAsync(repoResult);

            // Act
            var result = await _reservationService.GetReservationsByCustomerPaginatedAsync(customerId, CancellationToken.None, page, pageSize).ConfigureAwait(true);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(1, result.TotalCount);
            Assert.Equal(page, result.Page);
            Assert.Equal(pageSize, result.PageSize);
            Assert.Equal(1, result.CurrentItems);
            Assert.Single(result.Items);

            _mockReservationRepository.Verify(
                x => x.GetReservationsByCustomerPaginatedAsync(customerId, page, pageSize, It.IsAny<CancellationToken>()), Times.Once);

            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetReservationsWithDetailsAsync_ReturnsReservations()
        {
            // Arrange
            var reservations = new List<Reservation>
        {
            new Reservation
            {
                Id = 1,
                OfferId = 7,
                CustomerId = 3,
                Quantity = 1,
                PurchaseTotal = 2m,
                ReservedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(30),
                Offer = new Offer(),
                Customer = new Customer()
            },
            new Reservation
            {
                Id = 2,
                OfferId = 8,
                CustomerId = 3,
                Quantity = 2,
                PurchaseTotal = 4m,
                ReservedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(30),
                Offer = new Offer(),
                Customer = new Customer()
            }
        };

            _mockReservationRepository
                .Setup(x => x.GetAllWithDetails(It.IsAny<CancellationToken>()))
                .ReturnsAsync(reservations);

            // Act
            var result = await _reservationService.GetReservationsWithDetailsAsync(CancellationToken.None).ConfigureAwait(true);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(2, result.Count());

            _mockReservationRepository.Verify(x => x.GetAllWithDetails(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetReservationWithDetailsAsync_WhenDoesNotExist_ThrowsReservationNotFoundException()
        {
            // Arrange
            var id = 300;

            _mockReservationRepository
                .Setup(x => x.GetByIdWithDetailsAsync(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Reservation?)null);

            // Act + Assert
            await Assert.ThrowsAsync<ReservationNotFoundException>(() =>
                    _reservationService.GetReservationWithDetailsAsync(id, CancellationToken.None)).ConfigureAwait(true);

            _mockReservationRepository.Verify(x => x.GetByIdWithDetailsAsync(id, It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetReservationWithDetailsAsync_WhenExists_ReturnsReservationDto()
        {
            // Arrange
            var id = 10;

            var entity = new Reservation
            {
                Id = id,
                OfferId = 1,
                CustomerId = 2,
                Quantity = 3,
                PurchaseTotal = 6m,
                ReservedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(20),
                Offer = new Offer(),
                Customer = new Customer()
            };

            _mockReservationRepository
                .Setup(x => x.GetByIdWithDetailsAsync(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(entity);

            // Act
            var result = await _reservationService.GetReservationWithDetailsAsync(id, CancellationToken.None).ConfigureAwait(true);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(id, result.Id);
            Assert.Equal(entity.OfferId, result.OfferId);
            Assert.Equal(entity.CustomerId, result.CustomerId);

            _mockReservationRepository.Verify(x => x.GetByIdWithDetailsAsync(id, It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }
        [Fact]
        public async Task CreateReservationAsync_WhenCustomerNotFound_ThrowsCustomerNotFoundException()
        {
            // Arrange
            var customerId = 5;
            var model = new CreateReservationRequest { OfferId = 10, Quantity = 1 };

            _mockCustomerRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), customerId))
                .ReturnsAsync((Customer?)null);

            // Act + Assert
            await Assert.ThrowsAsync<CustomerNotFoundException>(
                () => _reservationService.CreateReservationAsync(customerId, model, CancellationToken.None))
                .ConfigureAwait(true);

            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>()), Times.Never);
            _mockOfferRepository.Verify(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), It.IsAny<int>()), Times.Never);
            _mockOfferRepository.Verify(x => x.TryDecrementQuantityAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
            _mockReservationRepository.Verify(x => x.AddAsync(It.IsAny<Reservation>(), It.IsAny<CancellationToken>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CreateReservationAsync_WhenOfferNotFound_RollsBackThrowsOfferNotFoundException()
        {
            // Arrange
            var customerId = 5;
            var model = new CreateReservationRequest { OfferId = 10, Quantity = 1 };

            _mockCustomerRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), customerId))
                .ReturnsAsync(new Customer { Id = customerId });

            _mockUnitOfWork
                .Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>()))
                .Returns(Task.CompletedTask);

            _mockOfferRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), model.OfferId))
                .ReturnsAsync((Offer?)null);

            _mockUnitOfWork
                .Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act + Assert
            await Assert.ThrowsAsync<OfferNotFoundException>(
                () => _reservationService.CreateReservationAsync(customerId, model, CancellationToken.None))
                .ConfigureAwait(true);

            _mockOfferRepository.Verify(x => x.TryDecrementQuantityAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
            _mockReservationRepository.Verify(x => x.AddAsync(It.IsAny<Reservation>(), It.IsAny<CancellationToken>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);

            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task CreateReservationAsync_WhenTryDecrementReturnsFalse_RollsBackAndThrowsInsufficientOfferQuantity()
        {
            // Arrange
            var customerId = 5;
            var model = new CreateReservationRequest { OfferId = 10, Quantity = 5 };

            var offer = new Offer { Id = 10, Quantity = 10, DiscountedPrice = 3m };

            _mockCustomerRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), customerId))
                .ReturnsAsync(new Customer { Id = customerId });

            _mockUnitOfWork
                .Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>()))
                .Returns(Task.CompletedTask);

            _mockOfferRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), model.OfferId))
                .ReturnsAsync(offer);

            _mockOfferRepository
                .Setup(x => x.TryDecrementQuantityAsync(model.OfferId, model.Quantity, It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            _mockUnitOfWork
                .Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act + Assert
            await Assert.ThrowsAsync<InsufficientOfferQuantityException>(
                () => _reservationService.CreateReservationAsync(customerId, model, CancellationToken.None))
                .ConfigureAwait(true);

            _mockReservationRepository.Verify(x => x.AddAsync(It.IsAny<Reservation>(), It.IsAny<CancellationToken>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);

            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockOfferRepository.Verify(x => x.TryDecrementQuantityAsync(model.OfferId, model.Quantity, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task CreateReservationAsync_ReservationQualifies_DecrementsQuantityAndCommitsReturnsDto()
        {
            // Arrange
            var customerId = 5;
            var model = new CreateReservationRequest { OfferId = 10, Quantity = 2 };

            var now = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
            _mockClock.Setup(x => x.UtcNow).Returns(now);

            var customer = new Customer { Id = customerId };

            var offer = new Offer
            {
                Id = 10,
                Quantity = 999,
                DiscountedPrice = 3m
            };

            _mockCustomerRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), customerId))
                .ReturnsAsync(customer);

            _mockUnitOfWork
                .Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>()))
                .Returns(Task.CompletedTask);

            _mockOfferRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), model.OfferId))
                .ReturnsAsync(offer);

            _mockOfferRepository
                .Setup(x => x.TryDecrementQuantityAsync(model.OfferId, model.Quantity, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            _mockGlobalSettingsService
                .Setup(x => x.GetReservationLimitMinutesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(30);

            _mockReservationRepository
                .Setup(x => x.AddAsync(It.IsAny<Reservation>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Reservation x, CancellationToken _) => x);

            _mockUnitOfWork
                .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            _mockUnitOfWork
                .Setup(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act
            var result = await _reservationService
                .CreateReservationAsync(customerId, model, CancellationToken.None)
                .ConfigureAwait(true);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(model.OfferId, result.OfferId);
            Assert.Equal(customerId, result.CustomerId);
            Assert.Equal(model.Quantity, result.Quantity);
            Assert.Equal(model.Quantity * offer.DiscountedPrice, result.PurchaseTotal);
            Assert.Equal(now, result.ReservedAt);
            Assert.Equal(now.AddMinutes(30), result.ExpiresAt);

            _mockOfferRepository.Verify(x => x.TryDecrementQuantityAsync(model.OfferId, model.Quantity, It.IsAny<CancellationToken>()), Times.Once);

            _mockReservationRepository.Verify(
                x => x.AddAsync(It.Is<Reservation>(r =>
                        r.OfferId == offer.Id &&
                        r.CustomerId == customer.Id &&
                        r.Quantity == model.Quantity &&
                        r.ReservedAt == now &&
                        r.PurchaseTotal == model.Quantity * offer.DiscountedPrice &&
                        r.ExpiresAt == now.AddMinutes(30)
                    ),
                    It.IsAny<CancellationToken>()),
                Times.Once);

            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CreateReservationAsync_WhenSaveChangesThrows_RollsBackAndReThrowsException()
        {
            // Arrange
            var customerId = 5;
            var model = new CreateReservationRequest { OfferId = 10, Quantity = 2 };

            _mockCustomerRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), customerId))
                .ReturnsAsync(new Customer { Id = customerId });

            _mockUnitOfWork
                .Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>()))
                .Returns(Task.CompletedTask);

            _mockOfferRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), model.OfferId))
                .ReturnsAsync(new Offer { Id = 10, DiscountedPrice = 3m });

            _mockOfferRepository
                .Setup(x => x.TryDecrementQuantityAsync(model.OfferId, model.Quantity, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            _mockGlobalSettingsService
                .Setup(x => x.GetReservationLimitMinutesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(30);

            _mockReservationRepository
                .Setup(x => x.AddAsync(It.IsAny<Reservation>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Reservation x, CancellationToken _) => x);

            _mockUnitOfWork
                .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("DB error"));

            _mockUnitOfWork
                .Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act + Assert
            await Assert.ThrowsAsync<Exception>(
                () => _reservationService.CreateReservationAsync(customerId, model, CancellationToken.None))
                .ConfigureAwait(true);

            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task DeleteReservationAsync_WhenNotFound_ThrowsReservationNotFoundException()
        {
            // Arrange
            var id = 111;

            _mockReservationRepository
                .Setup(x => x.GetByIdWithDetailsAsync(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Reservation?)null);

            // Act + Assert
            await Assert.ThrowsAsync<ReservationNotFoundException>(() =>
                     _reservationService.DeleteReservationAsync(id, CancellationToken.None)).ConfigureAwait(true);

            _mockReservationRepository.Verify(x => x.Delete(It.IsAny<Reservation>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task DeleteReservationAsync_WhenFound_DeletesReservationAndOfferQuantityIncreases()
        {
            // Arrange
            var id = 10;

            var offer = new Offer { Id = 5, Quantity = 3, DiscountedPrice = 1m };
            var entity = new Reservation
            {
                Id = id,
                OfferId = offer.Id,
                CustomerId = 1,
                Quantity = 2,
                Offer = offer,
                Customer = new Customer()
            };

            _mockReservationRepository
                .Setup(x => x.GetByIdWithDetailsAsync(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(entity);

            _mockUnitOfWork
                .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            // Act
            await _reservationService.DeleteReservationAsync(id, CancellationToken.None).ConfigureAwait(true);

            // Assert
            Assert.Equal(5, offer.Quantity);

            _mockReservationRepository.Verify(x => x.Delete(It.Is<Reservation>(r => r.Id == id)), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task CleanReservationsAsync_WhenNoExpiredActiveReservations_ReturnsZero()
        {
            // Arrange
            var now = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
            _mockClock.Setup(x => x.UtcNow).Returns(now);

            _mockReservationRepository
                .Setup(x => x.GetAllByConditionWithDetails(
                    It.IsAny<Expression<Func<Reservation, bool>>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<Reservation>());

            // Act
            var result = await _reservationService
                .CleanReservationsAsync(CancellationToken.None)
                .ConfigureAwait(true);

            // Asset
            Assert.Equal(0, result);

            _mockReservationRepository.Verify(x => x.Delete(It.IsAny<Reservation>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CleanReservationsAsync_WhenExpiredActiveReservationsExist_DeletesReservationsAndIncreasesOfferQuantities()
        {
            // Arrange
            var now = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
            _mockClock.Setup(x => x.UtcNow).Returns(now);

            var offer1 = new Offer { Id = 1, Quantity = 5, DiscountedPrice = 1m };
            var offer2 = new Offer { Id = 2, Quantity = 10, DiscountedPrice = 1m };

            var r1 = new Reservation
            {
                Id = 100,
                IsCompleted = false,
                ExpiresAt = now.AddMinutes(-1),
                Quantity = 2,
                Offer = offer1,
                Customer = new Customer()
            };

            var r2 = new Reservation
            {
                Id = 200,
                IsCompleted = false,
                ExpiresAt = now.AddMinutes(-10),
                Quantity = 3,
                Offer = offer2,
                Customer = new Customer()
            };

            var reservations = new List<Reservation> { r1, r2 };

            Expression<Func<Reservation, bool>>? capturedExpr = null;

            _mockReservationRepository
                .Setup(x => x.GetAllByConditionWithDetails(
                    It.IsAny<Expression<Func<Reservation, bool>>>(),
                    It.IsAny<CancellationToken>()))
                .Callback<Expression<Func<Reservation, bool>>, CancellationToken>((x, _) => capturedExpr = x)
                .ReturnsAsync(reservations);

            _mockUnitOfWork
                .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            // Act
            var result = await _reservationService
                .CleanReservationsAsync(CancellationToken.None)
                .ConfigureAwait(true);

            // Asert
            Assert.Equal(2, result);

            Assert.Equal(7, offer1.Quantity);
            Assert.Equal(13, offer2.Quantity);

            _mockReservationRepository.Verify(x => x.Delete(It.Is<Reservation>(r => r.Id == 100)), Times.Once);
            _mockReservationRepository.Verify(x => x.Delete(It.Is<Reservation>(r => r.Id == 200)), Times.Once);

            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);

            Assert.NotNull(capturedExpr);
            var predicate = capturedExpr!.Compile();

            Assert.True(predicate(new Reservation { IsCompleted = false, ExpiresAt = now.AddSeconds(-1) }));
            Assert.False(predicate(new Reservation { IsCompleted = true, ExpiresAt = now.AddSeconds(-1) }));
            Assert.False(predicate(new Reservation { IsCompleted = false, ExpiresAt = now.AddMinutes(1) }));
        }

        [Fact]
        public async Task CleanReservationsAsync_WhenOfferIsNull_StillDeletesAndSave()
        {
            // Arrange
            var now = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
            _mockClock.Setup(x => x.UtcNow).Returns(now);

            var reservation = new Reservation
            {
                Id = 300,
                IsCompleted = false,
                ExpiresAt = now.AddMinutes(-5),
                Quantity = 2,
                Offer = null!,
                Customer = new Customer()
            };

            _mockReservationRepository
                .Setup(x => x.GetAllByConditionWithDetails(
                    It.IsAny<Expression<Func<Reservation, bool>>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<Reservation> { reservation });

            _mockUnitOfWork
                .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            // Act
            var result = await _reservationService
                .CleanReservationsAsync(CancellationToken.None)
                .ConfigureAwait(true);

            // Assert
            Assert.Equal(1, result);

            _mockReservationRepository.Verify(x => x.Delete(It.Is<Reservation>(r => r.Id == 300)), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }
    }
}
