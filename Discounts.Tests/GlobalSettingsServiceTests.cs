using Discounts.Application.Exceptions;
using Discounts.Application.Repositories;
using Discounts.Application.Services.Implementations;
using Discounts.Domain.Entities;
using Microsoft.Extensions.Caching.Memory;
using Moq;

namespace Discounts.Tests
{
    public class GlobalSettingsServiceTests
    {
        private readonly Mock<IUnitOfWork> _mockUnitOfWork;
        private readonly Mock<IGlobalSettingsRepository> _mockGlobalSettingsRepository;
        private readonly IMemoryCache _memoryCache;
        private readonly GlobalSettingsService _globalSettingsService;

        public GlobalSettingsServiceTests()
        {
            _mockUnitOfWork = new Mock<IUnitOfWork>();
            _mockGlobalSettingsRepository = new Mock<IGlobalSettingsRepository>();
            _memoryCache = new MemoryCache(new MemoryCacheOptions());

            _globalSettingsService = new GlobalSettingsService(
                _mockUnitOfWork.Object,
                _memoryCache,
                _mockGlobalSettingsRepository.Object);
        }

        [Fact]
        public async Task GetAllAsync_WhenSettingsExist_ReturnsGlobalSettingsDtos()
        {
            // Arrange
            var entities = new List<GlobalSettings>
            {
                new GlobalSettings { Id = 1, Key = "ReservationLimitMinutes", Value = "45" },
                new GlobalSettings { Id = 2, Key = "MerchantEditLimitHours", Value = "12" },
            };

            _mockGlobalSettingsRepository
                .Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(entities);

            // Act
            var result = (await _globalSettingsService.GetAllAsync(CancellationToken.None).ConfigureAwait(true)).ToList();

            // Assert
            Assert.Equal(2, result.Count);
            Assert.Contains(result, x => x.Id == 1 && x.Key == "ReservationLimitMinutes" && x.Value == "45");
            Assert.Contains(result, x => x.Id == 2 && x.Key == "MerchantEditLimitHours" && x.Value == "12");

            _mockGlobalSettingsRepository.Verify(r => r.GetAllAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetByIdAsync_WhenNotFound_ThrowsGlobalSettingsNotFoundException()
        {
            // Arrange
            var id = 123;

            _mockGlobalSettingsRepository
                .Setup(r => r.GetByIdAsync(It.IsAny<CancellationToken>(), id))
                .ReturnsAsync((GlobalSettings?)null);

            // Act + Assert
            await Assert.ThrowsAsync<GlobalSettingsNotFoundException>(() =>
                _globalSettingsService.GetByIdAsync(id, CancellationToken.None)).ConfigureAwait(true);

            _mockGlobalSettingsRepository.Verify(r => r.GetByIdAsync(It.IsAny<CancellationToken>(), id), Times.Once);
            _mockUnitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetByIdAsync_WhenFound_ReturnsMappedDto()
        {
            // Arrange
            var id = 10;
            var entity = new GlobalSettings { Id = id, Key = "ReservationLimitMinutes", Value = "60" };

            _mockGlobalSettingsRepository
                .Setup(r => r.GetByIdAsync(It.IsAny<CancellationToken>(), id))
                .ReturnsAsync(entity);

            // Act
            var dto = await _globalSettingsService.GetByIdAsync(id, CancellationToken.None).ConfigureAwait(true);

            // Assert
            Assert.NotNull(dto);
            Assert.Equal(id, dto!.Id);
            Assert.Equal("ReservationLimitMinutes", dto.Key);
            Assert.Equal("60", dto.Value);

            _mockGlobalSettingsRepository.Verify(r => r.GetByIdAsync(It.IsAny<CancellationToken>(), id), Times.Once);
            _mockUnitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task UpdateAsync_WhenNotFound_ThrowsGlobalSettingsNotFoundException()
        {
            // Arrange
            var id = 55;

            _mockGlobalSettingsRepository
                .Setup(r => r.GetByIdAsync(It.IsAny<CancellationToken>(), id))
                .ReturnsAsync((GlobalSettings?)null);

            // Act + Assert
            await Assert.ThrowsAsync<GlobalSettingsNotFoundException>(() =>
                _globalSettingsService.UpdateAsync(id, "new", CancellationToken.None)).ConfigureAwait(true);

            _mockGlobalSettingsRepository.Verify(r => r.GetByIdAsync(It.IsAny<CancellationToken>(), id), Times.Once);
            _mockUnitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task UpdateAsync_WhenFound_UpdatesAndSavesReturnsGlobalSettingsDto()
        {
            // Arrange
            var id = 1;
            var entity = new GlobalSettings { Id = id, Key = "ReservationLimitMinutes", Value = "30" };
            var newValue = "99";

            _mockGlobalSettingsRepository
                .Setup(r => r.GetByIdAsync(It.IsAny<CancellationToken>(), id))
                .ReturnsAsync(entity);

            _mockUnitOfWork
                .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            // Act
            var dto = await _globalSettingsService.UpdateAsync(id, newValue, CancellationToken.None).ConfigureAwait(true);

            // Assert
            Assert.Equal(id, dto.Id);
            Assert.Equal(entity.Key, dto.Key);
            Assert.Equal(newValue, dto.Value);

            // Assert
            Assert.Equal(newValue, entity.Value);

            _mockGlobalSettingsRepository.Verify(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task GetReservationLimitMinutesAsync_WhenMissing_ReturnsDefault30()
        {
            // Arrange
            _mockGlobalSettingsRepository
                .Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<GlobalSettings>
                {
                    new GlobalSettings { Id = 1, Key = "SomeOtherKey", Value = "123" }
                });

            // Act
            var result = await _globalSettingsService.GetReservationLimitMinutesAsync(CancellationToken.None).ConfigureAwait(true);

            // Assert
            Assert.Equal(30, result);
            _mockGlobalSettingsRepository.Verify(x => x.GetAllAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task GetMerchantEditLimitHoursAsync_WhenDoesNotExist_ReturnsDefault24()
        {
            // Arrange
            _mockGlobalSettingsRepository
                .Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<GlobalSettings>());

            // Act
            var result = await _globalSettingsService.GetMerchantEditLimitHoursAsync(CancellationToken.None).ConfigureAwait(true);

            // Assert
            Assert.Equal(24, result);
            _mockGlobalSettingsRepository.Verify(r => r.GetAllAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task GetReservationLimitMinutesAsync_WhenExist_ReturnsParsedValue()
        {
            // Arrange
            _mockGlobalSettingsRepository
                .Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<GlobalSettings>
                {
                    new GlobalSettings { Id = 1, Key = "ReservationLimitMinutes", Value = "15" }
                });

            // Act
            var result = await _globalSettingsService.GetReservationLimitMinutesAsync(CancellationToken.None).ConfigureAwait(true);

            // Assert
            Assert.Equal(15, result);
            _mockGlobalSettingsRepository.Verify(r => r.GetAllAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task GetMerchantEditLimitHoursAsync_WhenExist_ReturnsParsedValue()
        {
            // Arrange
            _mockGlobalSettingsRepository
                .Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<GlobalSettings>
                {
                    new GlobalSettings { Id = 1, Key = "MerchantEditLimitHours", Value = "8" }
                });

            // Act
            var result = await _globalSettingsService.GetMerchantEditLimitHoursAsync(CancellationToken.None).ConfigureAwait(true);

            // Assert
            Assert.Equal(8, result);
            _mockGlobalSettingsRepository.Verify(r => r.GetAllAsync(It.IsAny<CancellationToken>()), Times.Once);
        }
    }
}
