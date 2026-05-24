using System.Data;
using System.Linq.Expressions;
using Discounts.Application.Exceptions;
using Discounts.Application.Exceptions.Auth;
using Discounts.Application.Exceptions.Auth.UpdateFailure;
using Discounts.Application.Exceptions.Offer;
using Discounts.Application.Models.Auth.Register;
using Discounts.Application.Models.Merchant;
using Discounts.Application.Models.Pagination;
using Discounts.Application.Repositories;
using Discounts.Application.Services.Abstractions;
using Discounts.Application.Services.Implementations;
using Discounts.Domain.Entities;
using Discounts.Domain.Enums;
using Discounts.Domain.User;
using Moq;

namespace Discounts.Tests
{
    public class MerchantServiceTests
    {
        private readonly Mock<IUnitOfWork> _mockUnitOfWork;
        private readonly Mock<IUserService> _mockUserService;
        private readonly Mock<IUserRepository<Merchant>> _mockMerchantRepository;

        private readonly MerchantService _merchantService;

        public MerchantServiceTests()
        {
            _mockUnitOfWork = new Mock<IUnitOfWork>();
            _mockUserService = new Mock<IUserService>();
            _mockMerchantRepository = new Mock<IUserRepository<Merchant>>();

            _merchantService = new MerchantService(
                _mockUnitOfWork.Object,
                _mockUserService.Object,
                _mockMerchantRepository.Object
            );
        }

        [Fact]
        public async Task GetMerchantsAsync_WhenMerchantsExist_ReturnsMerchantDtos()
        {
            // Arrange
            var merchants = new List<Merchant>
            {
                new Merchant { Id = 1, CompanyName = "A", UserId = 11, User = new AppUser() },
                new Merchant { Id = 2, CompanyName = "B", UserId = 22, User = new AppUser() }
            };

            _mockMerchantRepository
                .Setup(x => x.GetAllWithDetails(It.IsAny<CancellationToken>()))
                .ReturnsAsync(merchants);

            // Act
            var result = await _merchantService.GetMerchantsAsync(CancellationToken.None).ConfigureAwait(true);

            // Assert
            var list = result.ToList();
            Assert.Equal(2, list.Count);
            Assert.Contains(list, x => x.Id == 2);

            _mockMerchantRepository.Verify(x => x.GetAllWithDetails(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CountMerchants_WhenMerchantsExist_ReturnsCount()
        {
            // Arrange
            _mockMerchantRepository
                .Setup(x => x.GetTotalCount(It.IsAny<CancellationToken>()))
                .ReturnsAsync(7);

            // Act
            var result = await _merchantService.CountMerchants(CancellationToken.None).ConfigureAwait(true);

            // Assert
            Assert.Equal(7, result);
            _mockMerchantRepository.Verify(x => x.GetTotalCount(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetMerchantAsync_WhenExists_ReturnsMerchantDto()
        {
            // Arrange
            var id = 10;
            var entity = new Merchant { Id = id, CompanyName = "Shop", UserId = 100, User = new AppUser() };

            _mockMerchantRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id))
                .ReturnsAsync(entity);

            // Act
            var result = await _merchantService.GetMerchantAsync(id, CancellationToken.None).ConfigureAwait(true);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(id, result.Id);

            _mockMerchantRepository.Verify(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetMerchantAsync_WhenMissing_ThrowsMerchantNotFoundException()
        {
            // Arrange
            var id = 10;

            _mockMerchantRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id))
                .ReturnsAsync((Merchant?)null);

            // Act + Assert
            await Assert.ThrowsAsync<MerchantNotFoundException>(
                () => _merchantService.GetMerchantAsync(id, CancellationToken.None)).ConfigureAwait(true);

            _mockMerchantRepository.Verify(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetMerchantsPaginatedAsync_ReturnsPaginatedResult()
        {
            // Arrange
            var query = new QueryParameters { Page = 2, PageSize = 3, Search = "a" };

            var repoResult = new PaginatedResult<Merchant>
            {
                Items = new List<Merchant>
                {
                    new Merchant { Id = 1, CompanyName = "AQ", UserId = 11, User = new AppUser() },
                    new Merchant { Id = 2, CompanyName = "AAQQQ", UserId = 22, User = new AppUser() },
                    new Merchant { Id = 3, CompanyName = "ABKKQQ", UserId = 33, User = new AppUser() }
                },
                Page = query.Page,
                PageSize = query.PageSize,
                TotalCount = 100,
                CurrentItems = 3
            };

            _mockMerchantRepository
                .Setup(x => x.GetPaginatedWithUserAsync(
                    It.Is<QueryParameters>(p => p.Page == query.Page && p.PageSize == query.PageSize && p.Search == query.Search),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(repoResult);

            // Act
            var result = await _merchantService.GetMerchantsPaginatedAsync(query, CancellationToken.None).ConfigureAwait(true);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(query.Page, result.Page);
            Assert.Equal(query.PageSize, result.PageSize);
            Assert.Equal(100, result.TotalCount);
            Assert.Equal(3, result.Items.Count());

            _mockMerchantRepository.Verify(x => x.GetPaginatedWithUserAsync(
                It.Is<QueryParameters>(p => p.Page == query.Page && p.PageSize == query.PageSize && p.Search == query.Search),
                It.IsAny<CancellationToken>()), Times.Once);

            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task DeleteMerchantAsync_WhenMerchantMissing_ThrowsMerchantNotFoundException()
        {
            // Arrange
            var id = 10;

            _mockMerchantRepository
                .Setup(x => x.GetWithAllDetails(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Merchant?)null);

            // Act + Assert
            await Assert.ThrowsAsync<MerchantNotFoundException>(
                () => _merchantService.DeleteMerchantAsync(id, CancellationToken.None)).ConfigureAwait(true);

            _mockMerchantRepository.Verify(x => x.GetWithAllDetails(id, It.IsAny<CancellationToken>()), Times.Once);

            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task DeleteMerchantAsync_WhenHasOngoingOffer_ThrowsMerchantHasOngoingOfferException()
        {
            // Arrange
            var id = 10;

            var merchant = new Merchant
            {
                Id = id,
                UserId = 55,
                User = new AppUser(),
                Offers = new List<Offer>
                {
                    new Offer { Id = 1, Status = OfferStatus.Pending }
                }
            };

            _mockMerchantRepository
                .Setup(x => x.GetWithAllDetails(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(merchant);

            // Act + Assert
            await Assert.ThrowsAsync<MerchantHasOngoingOfferException>(
                () => _merchantService.DeleteMerchantAsync(id, CancellationToken.None)).ConfigureAwait(true);

            _mockMerchantRepository.Verify(x => x.GetWithAllDetails(id, It.IsAny<CancellationToken>()), Times.Once);

            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>()), Times.Never);
            _mockMerchantRepository.Verify(x => x.Delete(It.IsAny<Merchant>()), Times.Never);
            _mockUserService.Verify(x => x.DeleteUserByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task DeleteMerchantAsync_WhenValid_DeletesMerchant()
        {
            // Arrange
            var id = 10;

            var merchant = new Merchant
            {
                Id = id,
                UserId = 55,
                User = new AppUser(),
                Offers = new List<Offer>
                {
                    new Offer { Id = 1, Status = OfferStatus.Expired },
                    new Offer { Id = 2, Status = OfferStatus.Rejected }
                }
            };

            _mockMerchantRepository
                .Setup(x => x.GetWithAllDetails(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(merchant);

            _mockUnitOfWork.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

            _mockUserService
                .Setup(x => x.DeleteUserByIdAsync(merchant.UserId, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act
            await _merchantService.DeleteMerchantAsync(id, CancellationToken.None).ConfigureAwait(true);

            // Assert
            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>()), Times.Once);

            _mockMerchantRepository.Verify(x => x.Delete(It.Is<Merchant>(m => m.Id == id)), Times.Once);
            _mockUserService.Verify(x => x.DeleteUserByIdAsync(merchant.UserId, It.IsAny<CancellationToken>()), Times.Once);

            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task DeleteMerchantAsync_WhenUserServiceThrows_RollsBackAndRethrowsException()
        {
            // Arrange
            var id = 10;

            var merchant = new Merchant
            {
                Id = id,
                UserId = 55,
                User = new AppUser(),
                Offers = new List<Offer>()
            };

            _mockMerchantRepository
                .Setup(x => x.GetWithAllDetails(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(merchant);

            _mockUnitOfWork.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

            _mockUserService
                .Setup(x => x.DeleteUserByIdAsync(merchant.UserId, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("boom"));

            // Act + Assert
            await Assert.ThrowsAsync<Exception>(
                () => _merchantService.DeleteMerchantAsync(id, CancellationToken.None)).ConfigureAwait(true);

            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);

            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task RegisterMerchantAsync_WhenCompanyNameNotUnique_ThrowsCompanyNameNotUniqueExceptionn()
        {
            // Arrange
            var model = new MerchantRegisterModel
            {
                CompanyName = "ACME",
                Email = "a@a.com",
                Password = "P@ssw0rd!",
                UserName = "u"
            };

            _mockMerchantRepository
                .Setup(x => x.ExistsAsync(It.IsAny<Expression<Func<Merchant, bool>>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            // Act + Assert
            await Assert.ThrowsAsync<CompanyNameNotUniqueException>(
                () => _merchantService.RegisterMerchantAsync(model, CancellationToken.None)).ConfigureAwait(true);

            _mockMerchantRepository.Verify(x => x.ExistsAsync(It.IsAny<Expression<Func<Merchant, bool>>>(), It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>()), Times.Never);
        }

        [Fact]
        public async Task RegisterMerchantAsync_WhenSuccessful_RegistersUserAddsMerchant()
        {
            // Arrange
            var model = new MerchantRegisterModel
            {
                CompanyName = "ACME",
                Email = "a@a.com",
                Password = "P@ssw0rd!",
                UserName = "u",
                PhoneNumber = "555"
            };

            _mockMerchantRepository
                .Setup(x => x.ExistsAsync(It.IsAny<Expression<Func<Merchant, bool>>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            _mockUnitOfWork.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

            _mockUserService
                .Setup(x => x.RegisterAsync(It.IsAny<UserRegisterRequestModel>(), nameof(Merchant), It.IsAny<CancellationToken>()))
                .ReturnsAsync(55);

            _mockMerchantRepository
                .Setup(x => x.AddAsync(It.IsAny<Merchant>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Merchant merchant, CancellationToken _) =>
                {
                    merchant.Id = 99;
                    return merchant;
                });

            _mockUserService
                .Setup(x => x.AddClaimsAsync(55, "ProfileId", "99"))
                .Returns(Task.CompletedTask);

            // Act
            await _merchantService.RegisterMerchantAsync(model, CancellationToken.None).ConfigureAwait(true);

            // Assert
            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>()), Times.Once);

            _mockUserService.Verify(x => x.RegisterAsync(
                It.IsAny<UserRegisterRequestModel>(),
                nameof(Merchant),
                It.IsAny<CancellationToken>()), Times.Once);

            _mockMerchantRepository.Verify(x => x.AddAsync(It.Is<Merchant>(m =>
                m.CompanyName == model.CompanyName &&
                m.UserId == 55
            ), It.IsAny<CancellationToken>()), Times.Once);

            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);

            _mockUserService.Verify(x => x.AddClaimsAsync(55, "ProfileId", "99"), Times.Once);

            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task RegisterMerchantAsync_WhenUserServiceThrows_RollsBackAndRethrowsException()
        {
            // Arrange
            var model = new MerchantRegisterModel { CompanyName = "ACME", Email = "a@a.com", Password = "P@ssw0rd!", UserName = "u" };

            _mockMerchantRepository
                .Setup(x => x.ExistsAsync(It.IsAny<Expression<Func<Merchant, bool>>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            _mockUnitOfWork.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

            _mockUserService
                .Setup(x => x.RegisterAsync(It.IsAny<UserRegisterRequestModel>(), nameof(Merchant), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new RegistrationFailureException());

            // Act + Assert
            await Assert.ThrowsAsync<RegistrationFailureException>(
                () => _merchantService.RegisterMerchantAsync(model, CancellationToken.None)).ConfigureAwait(true);

            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);

            _mockMerchantRepository.Verify(x => x.AddAsync(It.IsAny<Merchant>(), It.IsAny<CancellationToken>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task UpdateMerchantAsync_WhenMerchantMissing_ThrowsMerchantNotFoundException()
        {
            // Arrange
            var id = 10;
            var model = new UpdateMerchantRequest();

            _mockMerchantRepository
                .Setup(x => x.GetWithDetails(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Merchant?)null);

            // Act + Assert
            await Assert.ThrowsAsync<MerchantNotFoundException>(
                () => _merchantService.UpdateMerchantAsync(id, model, CancellationToken.None))
                .ConfigureAwait(true);

            _mockMerchantRepository.Verify(x => x.GetWithDetails(id, It.IsAny<CancellationToken>()), Times.Once);

            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<System.Data.IsolationLevel>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task UpdateMerchantAsync_WhenUserNameProvidedAndNotUnique_ThrowsUsernameNotUniqueException()
        {
            // Arrange
            var id = 10;
            var merchant = new Merchant
            {
                Id = id,
                UserId = 55,
                CompanyName = "OldCo",
                User = new AppUser { UserName = "old" }
            };

            var model = new UpdateMerchantRequest
            {
                UserName = "newname",
                CompanyName = "OldCo"
            };

            _mockMerchantRepository
                .Setup(x => x.GetWithDetails(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(merchant);

            _mockUnitOfWork
                .Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>()))
                .Returns(Task.CompletedTask);

            _mockUnitOfWork
                .Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            _mockUserService
                .Setup(x => x.CheckUserNameAsync(model.UserName!, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            // Act + Assert
            await Assert.ThrowsAsync<UsernameNotUniqueException>(
                () => _merchantService.UpdateMerchantAsync(id, model, CancellationToken.None))
                .ConfigureAwait(true);

            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<System.Data.IsolationLevel>()), Times.Once);
            _mockUserService.Verify(x => x.CheckUserNameAsync(model.UserName!, It.IsAny<CancellationToken>()), Times.Once);

            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);

            Assert.Equal("old", merchant.User.UserName);
        }

        [Fact]
        public async Task UpdateMerchantAsync_WhenPasswordProvidedButChangeFails_ThrowsPasswordChangeFailureException()
        {
            // Arrange
            var id = 10;
            var merchant = new Merchant
            {
                Id = id,
                UserId = 55,
                CompanyName = "OldCo",
                User = new AppUser { UserName = "old" }
            };

            var model = new UpdateMerchantRequest
            {
                Password = "oldPass",
                NewPassword = "newPass",
                CompanyName = "OldCo"
            };

            _mockMerchantRepository
                .Setup(x => x.GetWithDetails(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(merchant);

            _mockUnitOfWork.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

            _mockUserService
                .Setup(x => x.ChangePasswordAsync(merchant.UserId, model.Password!, model.NewPassword!, It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            // Act + Assert
            await Assert.ThrowsAsync<PasswordChangeFailureException>(
                () => _merchantService.UpdateMerchantAsync(id, model, CancellationToken.None))
                .ConfigureAwait(true);

            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<System.Data.IsolationLevel>()), Times.Once);
            _mockUserService.Verify(x => x.ChangePasswordAsync(merchant.UserId, model.Password!, model.NewPassword!, It.IsAny<CancellationToken>()), Times.Once);

            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task UpdateMerchantAsync_WhenEmailProvidedButChangeFails_ThrowsEmailChangeFailureException()
        {
            // Arrange
            var id = 10;
            var merchant = new Merchant
            {
                Id = id,
                UserId = 55,
                CompanyName = "OldCo",
                User = new AppUser()
            };

            var model = new UpdateMerchantRequest
            {
                Email = "new@a.com",
                CompanyName = "OldCo"
            };

            _mockMerchantRepository
                .Setup(x => x.GetWithDetails(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(merchant);

            _mockUnitOfWork.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

            _mockUserService
                .Setup(x => x.ChangeEmailAsync(model.Email!, merchant.UserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            // Act + Assert
            await Assert.ThrowsAsync<EmailChangeFailureException>(
                () => _merchantService.UpdateMerchantAsync(id, model, CancellationToken.None))
                .ConfigureAwait(true);

            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<System.Data.IsolationLevel>()), Times.Once);
            _mockUserService.Verify(x => x.ChangeEmailAsync(model.Email!, merchant.UserId, It.IsAny<CancellationToken>()), Times.Once);

            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task UpdateMerchantAsync_WhenPhoneProvidedButChangeFails_ThrowsPhoneChangeFailureException()
        {
            // Arrange
            var id = 10;
            var merchant = new Merchant
            {
                Id = id,
                UserId = 55,
                CompanyName = "OldCo",
                User = new AppUser()
            };

            var model = new UpdateMerchantRequest
            {
                PhoneNumber = "555",
                CompanyName = "OldCo"
            };

            _mockMerchantRepository
                .Setup(x => x.GetWithDetails(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(merchant);

            _mockUnitOfWork.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

            _mockUserService
                .Setup(x => x.ChangePhoneNumberAsync(model.PhoneNumber!, merchant.UserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            // Act + Assert
            await Assert.ThrowsAsync<PhoneChangeFailureException>(
                () => _merchantService.UpdateMerchantAsync(id, model, CancellationToken.None))
                .ConfigureAwait(true);

            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<System.Data.IsolationLevel>()), Times.Once);
            _mockUserService.Verify(x => x.ChangePhoneNumberAsync(model.PhoneNumber!, merchant.UserId, It.IsAny<CancellationToken>()), Times.Once);

            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task UpdateMerchantAsync_WhenCompanyNameChangedAndNotUnique_ThrowsCompanyNameNotUniqueException()
        {
            // Arrange
            var id = 10;
            var merchant = new Merchant
            {
                Id = id,
                UserId = 55,
                CompanyName = "OldCo",
                User = new AppUser()
            };

            var model = new UpdateMerchantRequest
            {
                CompanyName = "NewCo"
            };

            _mockMerchantRepository
                .Setup(x => x.GetWithDetails(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(merchant);

            _mockUnitOfWork.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

            _mockMerchantRepository
                .Setup(x => x.ExistsAsync(It.IsAny<Expression<Func<Merchant, bool>>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            // Act + Assert
            await Assert.ThrowsAsync<CompanyNameNotUniqueException>(
                () => _merchantService.UpdateMerchantAsync(id, model, CancellationToken.None))
                .ConfigureAwait(true);

            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<System.Data.IsolationLevel>()), Times.Once);

            _mockMerchantRepository.Verify(x => x.ExistsAsync(
                It.IsAny<Expression<Func<Merchant, bool>>>(),
                It.IsAny<CancellationToken>()), Times.Once);

            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task UpdateMerchantAsync_WhenAllValid_UpdatesSaves()
        {
            // Arrange
            var id = 10;
            var merchant = new Merchant
            {
                Id = id,
                UserId = 55,
                CompanyName = "OldCo",
                User = new AppUser { UserName = "old" }
            };

            var model = new UpdateMerchantRequest
            {
                UserName = "new",
                Email = "new@a.com",
                PhoneNumber = "555",
                CompanyName = "OldCo"
            };

            _mockMerchantRepository
                .Setup(x => x.GetWithDetails(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(merchant);

            _mockUnitOfWork.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

            _mockUserService
                .Setup(x => x.CheckUserNameAsync(model.UserName!, It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            _mockUserService
                .Setup(x => x.ChangeEmailAsync(model.Email!, merchant.UserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            _mockUserService
                .Setup(x => x.ChangePhoneNumberAsync(model.PhoneNumber!, merchant.UserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            // Act
            await _merchantService.UpdateMerchantAsync(id, model, CancellationToken.None).ConfigureAwait(true);

            // Assert
            Assert.Equal("new", merchant.User.UserName);

            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<System.Data.IsolationLevel>()), Times.Once);

            _mockUserService.Verify(x => x.CheckUserNameAsync(model.UserName!, It.IsAny<CancellationToken>()), Times.Once);
            _mockUserService.Verify(x => x.ChangeEmailAsync(model.Email!, merchant.UserId, It.IsAny<CancellationToken>()), Times.Once);
            _mockUserService.Verify(x => x.ChangePhoneNumberAsync(model.PhoneNumber!, merchant.UserId, It.IsAny<CancellationToken>()), Times.Once);

            _mockMerchantRepository.Verify(x => x.ExistsAsync(It.IsAny<Expression<Func<Merchant, bool>>>(), It.IsAny<CancellationToken>()), Times.Never);

            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task ChangeAccountStatusCustomerAsync_WhenMerchantMissing_ThrowsMerchantNotFoundException()
        {
            // Arrange
            var id = 10;

            _mockMerchantRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id))
                .ReturnsAsync((Merchant?)null);

            // Act + Assert
            await Assert.ThrowsAsync<MerchantNotFoundException>(
                () => _merchantService.ChangeAccountStatusCustomerAsync(id, AccountStatus.Active, CancellationToken.None)).ConfigureAwait(true);

            _mockMerchantRepository.Verify(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id), Times.Once);

            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task ChangeAccountStatusCustomerAsync_WhenBlocked_BlocksUser()
        {
            // Arrange
            var id = 10;
            var userId = 55;
            var blockUntil = DateTime.UtcNow.AddDays(1);

            var merchant = new Merchant
            {
                Id = id,
                UserId = userId,
                Status = AccountStatus.Active,
                User = new AppUser()
            };

            _mockMerchantRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id))
                .ReturnsAsync(merchant);

            _mockUnitOfWork.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

            _mockUserService
                .Setup(x => x.BlockUserAsync(userId, It.IsAny<CancellationToken>(), blockUntil))
                .Returns(Task.CompletedTask);

            // Act
            await _merchantService.ChangeAccountStatusCustomerAsync(id, AccountStatus.Blocked, CancellationToken.None, blockUntil).ConfigureAwait(true);

            // Assert
            Assert.Equal(AccountStatus.Blocked, merchant.Status);

            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>()), Times.Once);
            _mockUserService.Verify(x => x.BlockUserAsync(userId, It.IsAny<CancellationToken>(), blockUntil), Times.Once);
            _mockUserService.Verify(x => x.UnblockUserAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);

            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task ChangeAccountStatusCustomerAsync_WhenActive_UnblocksUser()
        {
            // Arrange
            var id = 10;
            var userId = 55;

            var merchant = new Merchant
            {
                Id = id,
                UserId = userId,
                Status = AccountStatus.Blocked,
                User = new AppUser()
            };

            _mockMerchantRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id))
                .ReturnsAsync(merchant);

            _mockUnitOfWork.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

            _mockUserService
                .Setup(x => x.UnblockUserAsync(userId, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act
            await _merchantService.ChangeAccountStatusCustomerAsync(id, AccountStatus.Active, CancellationToken.None).ConfigureAwait(true);

            // Assert
            Assert.Equal(AccountStatus.Active, merchant.Status);

            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>()), Times.Once);
            _mockUserService.Verify(x => x.UnblockUserAsync(userId, It.IsAny<CancellationToken>()), Times.Once);
            _mockUserService.Verify(x => x.BlockUserAsync(It.IsAny<int>(), It.IsAny<CancellationToken>(), It.IsAny<DateTime?>()), Times.Never);

            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task ChangeAccountStatusMerchantAsync_WhenUserServiceThrows_RollsBackAndRethrowsException()
        {
            // Arrange
            var id = 10;
            var userId = 55;

            var merchant = new Merchant
            {
                Id = id,
                UserId = userId,
                Status = AccountStatus.Blocked,
                User = new AppUser()
            };

            _mockMerchantRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id))
                .ReturnsAsync(merchant);

            _mockUnitOfWork.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

            _mockUserService
                .Setup(x => x.UnblockUserAsync(userId, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("boom"));

            // Act + Assert
            await Assert.ThrowsAsync<Exception>(
                () => _merchantService.ChangeAccountStatusCustomerAsync(id, AccountStatus.Active, CancellationToken.None))
                .ConfigureAwait(true);

            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);

            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }
    }
}
