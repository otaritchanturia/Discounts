using System.Data;
using System.Linq.Expressions;
using Discounts.Application.Exceptions;
using Discounts.Application.Exceptions.Auth;
using Discounts.Application.Exceptions.Auth.UpdateFailure;
using Discounts.Application.Models.Auth.Register;
using Discounts.Application.Models.Customer;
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
    public class CustomerServiceTests
    {
        private readonly Mock<IUnitOfWork> _mockUnitOfWork;
        private readonly Mock<IUserService> _mockUserService;
        private readonly Mock<IUserRepository<Customer>> _mockCustomerRepository;

        private readonly CustomerService _customerService;

        public CustomerServiceTests()
        {
            _mockUnitOfWork = new Mock<IUnitOfWork>();
            _mockUserService = new Mock<IUserService>();
            _mockCustomerRepository = new Mock<IUserRepository<Customer>>();

            _customerService = new CustomerService(
                _mockUnitOfWork.Object,
                _mockUserService.Object,
                _mockCustomerRepository.Object
            );
        }

        [Fact]
        public async Task CountCustomers_WhenCustomersExist_ReturnsCount()
        {
            // Arrange
            _mockCustomerRepository
                .Setup(x => x.GetTotalCount(It.IsAny<CancellationToken>()))
                .ReturnsAsync(10);

            // Act
            var result = await _customerService.CountCustomers(CancellationToken.None).ConfigureAwait(true);

            // Assert
            Assert.Equal(10, result);
            _mockCustomerRepository.Verify(x => x.GetTotalCount(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetCustomersPaginatedAsync_ReturnsPaginatedResult()
        {
            // Arrange
            var query = new QueryParameters { Page = 2, PageSize = 3, Search = "a" };

            var repoResult = new PaginatedResult<Customer>
            {
                Items = new List<Customer>
                {
                    new Customer { Id = 1, Identifier = "111", Balance = 10m, UserId = 101, User = new AppUser() },
                    new Customer { Id = 2, Identifier = "222", Balance = 20m, UserId = 102, User = new AppUser() },
                    new Customer { Id = 3, Identifier = "333", Balance = 30m, UserId = 103, User = new AppUser() }
                },
                Page = query.Page,
                PageSize = query.PageSize,
                TotalCount = 20,
                CurrentItems = 3
            };

            _mockCustomerRepository
                .Setup(x => x.GetPaginatedWithUserAsync(
                    It.Is<QueryParameters>(p => p.Page == query.Page && p.PageSize == query.PageSize && p.Search == query.Search),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(repoResult);

            // Act
            var result = await _customerService.GetCustomersPaginatedAsync(query, CancellationToken.None).ConfigureAwait(true);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(query.Page, result.Page);
            Assert.Equal(query.PageSize, result.PageSize);
            Assert.Equal(20, result.TotalCount);
            Assert.Equal(3, result.Items.Count());

            _mockCustomerRepository.Verify(x => x.GetPaginatedWithUserAsync(
                It.Is<QueryParameters>(p => p.Page == query.Page && p.PageSize == query.PageSize && p.Search == query.Search),
                It.IsAny<CancellationToken>()), Times.Once);

            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetCustomerAsync_WhenExists_ReturnsCustomerDto()
        {
            // Arrange
            var id = 10;
            var entity = new Customer
            {
                Id = id,
                Identifier = "qwe",
                Balance = 12m,
                UserId = 100,
                User = new AppUser()
            };

            _mockCustomerRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id))
                .ReturnsAsync(entity);

            // Act
            var result = await _customerService.GetCustomerAsync(id, CancellationToken.None).ConfigureAwait(true);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(id, result.Id);

            _mockCustomerRepository.Verify(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetCustomerAsync_WhenMissing_ThrowsCustomerNotFoundException()
        {
            // Arrange
            var id = 10;

            _mockCustomerRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id))
                .ReturnsAsync((Customer?)null);

            // Act + Assert
            await Assert.ThrowsAsync<CustomerNotFoundException>(
                () => _customerService.GetCustomerAsync(id, CancellationToken.None)).ConfigureAwait(true);

            _mockCustomerRepository.Verify(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task ChangeAccountStatusCustomerAsync_WhenCustomerMissing_ThrowsCustomerNotFoundException()
        {
            // Arrange
            var id = 10;

            _mockCustomerRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id))
                .ReturnsAsync((Customer?)null);

            // Act + Assert
            await Assert.ThrowsAsync<CustomerNotFoundException>(
                () => _customerService.ChangeAccountStatusCustomerAsync(id, AccountStatus.Active, CancellationToken.None)).ConfigureAwait(true);

            _mockCustomerRepository.Verify(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id), Times.Once);

            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task ChangeAccountStatusCustomerAsync_WhenActive_BlocksUser()
        {
            // Arrange
            var id = 10;
            var userId = 55;
            var blockUntil = DateTime.UtcNow.AddDays(1);

            var customer = new Customer
            {
                Id = id,
                UserId = userId,
                Status = AccountStatus.Active,
                User = new AppUser()
            };

            _mockCustomerRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id))
                .ReturnsAsync(customer);

            _mockUnitOfWork.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(),It.IsAny<IsolationLevel>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

            _mockUserService
                .Setup(x => x.BlockUserAsync(userId, It.IsAny<CancellationToken>(), blockUntil))
                .Returns(Task.CompletedTask);

            // Act
            await _customerService.ChangeAccountStatusCustomerAsync(id, AccountStatus.Blocked, CancellationToken.None, blockUntil)
                .ConfigureAwait(true);

            // Assert
            Assert.Equal(AccountStatus.Blocked, customer.Status);

            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>()), Times.Once);
            _mockUserService.Verify(x => x.BlockUserAsync(userId, It.IsAny<CancellationToken>(), blockUntil), Times.Once);
            _mockUserService.Verify(x => x.UnblockUserAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);

            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task ChangeAccountStatusCustomerAsync_WhenBlocked_UnblocksUser()
        {
            // Arrange
            var id = 10;
            var userId = 55;

            var customer = new Customer
            {
                Id = id,
                UserId = userId,
                Status = AccountStatus.Blocked,
                User = new AppUser()
            };

            _mockCustomerRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id))
                .ReturnsAsync(customer);

            _mockUnitOfWork.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(),It.IsAny<IsolationLevel>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

            _mockUserService
                .Setup(x => x.UnblockUserAsync(userId, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act
            await _customerService.ChangeAccountStatusCustomerAsync(id, AccountStatus.Active, CancellationToken.None)
                .ConfigureAwait(true);

            // Assert
            Assert.Equal(AccountStatus.Active, customer.Status);

            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>()), Times.Once);
            _mockUserService.Verify(x => x.UnblockUserAsync(userId, It.IsAny<CancellationToken>()), Times.Once);
            _mockUserService.Verify(x => x.BlockUserAsync(It.IsAny<int>(), It.IsAny<CancellationToken>(), It.IsAny<DateTime?>()), Times.Never);

            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task ChangeAccountStatusCustomerAsync_WhenUserServiceThrows_RollsBackAndRethrowsException()
        {
            // Arrange
            var id = 10;
            var userId = 55;

            var customer = new Customer
            {
                Id = id,
                UserId = userId,
                Status = AccountStatus.Active,
                User = new AppUser()
            };

            _mockCustomerRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id))
                .ReturnsAsync(customer);

            _mockUnitOfWork.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(),It.IsAny<IsolationLevel>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

            _mockUserService
                .Setup(x => x.UnblockUserAsync(userId, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("boom"));

            // Act + Assert
            await Assert.ThrowsAsync<Exception>(
                () => _customerService.ChangeAccountStatusCustomerAsync(id, AccountStatus.Active, CancellationToken.None))
                .ConfigureAwait(true);

            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);

            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task RegisterCustomerAsync_WhenIdentifierNotUnique_ThrowsIdentifierNotUniqueException()
        {
            // Arrange
            var model = new CustomerRegisterModel
            {
                Identifier = "123",
                Email = "a@a.com",
                Password = "P@ssw0rd!",
                UserName = "u"
            };

            _mockCustomerRepository
                .Setup(x => x.ExistsAsync(It.IsAny<Expression<Func<Customer, bool>>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            // Act + Assert
            await Assert.ThrowsAsync<IdentifierNotUniqueException>(
                () => _customerService.RegisterCustomerAsync(model, CancellationToken.None))
                .ConfigureAwait(true);

            _mockCustomerRepository.Verify(x => x.ExistsAsync(It.IsAny<Expression<Func<Customer, bool>>>(), It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>()), Times.Never);
        }

        [Fact]
        public async Task RegisterCustomerAsync_WhenSuccessful_RegistersUser()
        {
            // Arrange
            var model = new CustomerRegisterModel
            {
                Identifier = "123",
                Email = "a@a.com",
                Password = "P@ssw0rd!",
                UserName = "u",
                PhoneNumber = "555"
            };

            _mockCustomerRepository
                .Setup(x => x.ExistsAsync(It.IsAny<Expression<Func<Customer, bool>>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            _mockUnitOfWork.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

            _mockUserService
                .Setup(x => x.RegisterAsync(It.IsAny<UserRegisterRequestModel>(), nameof(Customer), It.IsAny<CancellationToken>()))
                .ReturnsAsync(55);

            _mockCustomerRepository
                .Setup(x => x.AddAsync(It.IsAny<Customer>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Customer customer, CancellationToken _) =>
                {
                    customer.Id = 99;
                    return customer;
                });

            _mockUserService
                .Setup(x => x.AddClaimsAsync(55, "ProfileId", "99"))
                .Returns(Task.CompletedTask);

            // Act
            await _customerService.RegisterCustomerAsync(model, CancellationToken.None).ConfigureAwait(true);

            // Assert
            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>()), Times.Once);

            _mockUserService.Verify(x => x.RegisterAsync(
                It.IsAny<UserRegisterRequestModel>(),
                nameof(Customer),
                It.IsAny<CancellationToken>()), Times.Once);

            _mockCustomerRepository.Verify(x => x.AddAsync(It.Is<Customer>(c =>
                c.Identifier == model.Identifier &&
                c.UserId == 55
            ), It.IsAny<CancellationToken>()), Times.Once);

            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);

            _mockUserService.Verify(x => x.AddClaimsAsync(55, "ProfileId", "99"), Times.Once);

            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task RegisterCustomerAsync_WhenUserServiceThrows_RollsBackAndRethrowsException()
        {
            // Arrange
            var model = new CustomerRegisterModel { Identifier = "123", Email = "a@a.com", Password = "PassAWowrd123!!!", UserName = "u" };

            _mockCustomerRepository
                .Setup(x => x.ExistsAsync(It.IsAny<Expression<Func<Customer, bool>>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            _mockUnitOfWork.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(),It.IsAny<IsolationLevel>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

            _mockUserService
                .Setup(x => x.RegisterAsync(It.IsAny<UserRegisterRequestModel>(), nameof(Customer), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new RegistrationFailureException());

            // Act + Assert
            await Assert.ThrowsAsync<RegistrationFailureException>(
                () => _customerService.RegisterCustomerAsync(model, CancellationToken.None)).ConfigureAwait(true);

            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);

            _mockCustomerRepository.Verify(x => x.AddAsync(It.IsAny<Customer>(), It.IsAny<CancellationToken>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task DeleteCustomerAsync_WhenCustomerMissing_ThrowsCustomerNotFoundException()
        {
            // Arrange
            var id = 10;

            _mockCustomerRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id))
                .ReturnsAsync((Customer?)null);

            // Act + Assert
            await Assert.ThrowsAsync<CustomerNotFoundException>(
                () => _customerService.DeleteCustomerAsync(id, CancellationToken.None)).ConfigureAwait(true);

            _mockCustomerRepository.Verify(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id), Times.Once);
            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>()), Times.Never);
        }

        [Fact]
        public async Task DeleteCustomerAsync_WhenValid_DeletesCustomer_DeletesUser()
        {
            // Arrange
            var id = 10;
            var customer = new Customer { Id = id, UserId = 55, User = new AppUser() };

            _mockCustomerRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id))
                .ReturnsAsync(customer);

            _mockUnitOfWork.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(),It.IsAny<IsolationLevel>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

            _mockUserService
                .Setup(x => x.DeleteUserByIdAsync(customer.UserId, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act
            await _customerService.DeleteCustomerAsync(id, CancellationToken.None).ConfigureAwait(true);

            // Assert
            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>()), Times.Once);

            _mockCustomerRepository.Verify(x => x.Delete(It.Is<Customer>(c => c.Id == id)), Times.Once);
            _mockUserService.Verify(x => x.DeleteUserByIdAsync(customer.UserId, It.IsAny<CancellationToken>()), Times.Once);

            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task DeleteCustomerAsync_WhenUserServiceThrows_RollsBackAndRethrowsException()
        {
            // Arrange
            var id = 10;
            var customer = new Customer { Id = id, UserId = 55, User = new AppUser() };

            _mockCustomerRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<CancellationToken>(), id))
                .ReturnsAsync(customer);

            _mockUnitOfWork.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

            _mockUserService
                .Setup(x => x.DeleteUserByIdAsync(customer.UserId, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("boom"));

            // Act + Assert
            await Assert.ThrowsAsync<Exception>(
                () => _customerService.DeleteCustomerAsync(id, CancellationToken.None))
                .ConfigureAwait(true);

            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);

            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task UpdateCustomerAsync_WhenCustomerMissing_ThrowsCustomerNotFoundException()
        {
            // Arrange
            var id = 10;
            var model = new UpdateCustomerRequest();

            _mockCustomerRepository
                .Setup(x => x.GetWithDetails(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Customer?)null);

            // Act + Assert
            await Assert.ThrowsAsync<CustomerNotFoundException>(
                () => _customerService.UpdateCustomerAsync(id, model, CancellationToken.None)).ConfigureAwait(true);

            _mockCustomerRepository.Verify(x => x.GetWithDetails(id, It.IsAny<CancellationToken>()), Times.Once);

            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<System.Data.IsolationLevel>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task UpdateCustomerAsync_WhenUserNameProvidedAndNotUnique_ThrowsUsernameNotUniqueException()
        {
            // Arrange
            var id = 10;
            var customer = new Customer
            {
                Id = id,
                UserId = 55,
                Identifier = "111",
                User = new AppUser { UserName = "old" }
            };

            var model = new UpdateCustomerRequest
            {
                UserName = "newname",
                Identifier = "111"
            };

            _mockCustomerRepository
                .Setup(x => x.GetWithDetails(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(customer);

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
                () => _customerService.UpdateCustomerAsync(id, model, CancellationToken.None))
                .ConfigureAwait(true);

            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<System.Data.IsolationLevel>()), Times.Once);
            _mockUserService.Verify(x => x.CheckUserNameAsync(model.UserName!, It.IsAny<CancellationToken>()), Times.Once);

            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);

            Assert.Equal("old", customer.User.UserName);
        }

        [Fact]
        public async Task UpdateCustomerAsync_WhenPasswordProvidedButChangeFails_ThrowsPasswordChangeFailureException()
        {
            // Arrange
            var id = 10;
            var customer = new Customer
            {
                Id = id,
                UserId = 55,
                Identifier = "111",
                User = new AppUser { UserName = "old" }
            };

            var model = new UpdateCustomerRequest
            {
                Password = "oldPass",
                NewPassword = "newPass",
                Identifier = "111"
            };

            _mockCustomerRepository
                .Setup(x => x.GetWithDetails(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(customer);

            _mockUnitOfWork.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

            _mockUserService
                .Setup(x => x.ChangePasswordAsync(customer.UserId, model.Password!, model.NewPassword!, It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            // Act + Assert
            await Assert.ThrowsAsync<PasswordChangeFailureException>(
                () => _customerService.UpdateCustomerAsync(id, model, CancellationToken.None)).ConfigureAwait(true);

            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<System.Data.IsolationLevel>()), Times.Once);
            _mockUserService.Verify(x => x.ChangePasswordAsync(customer.UserId, model.Password!, model.NewPassword!, It.IsAny<CancellationToken>()), Times.Once);

            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task UpdateCustomerAsync_WhenEmailProvidedButChangeFails_ThrowsEmailChangeFailureException()
        {
            // Arrange
            var id = 10;
            var customer = new Customer
            {
                Id = id,
                UserId = 55,
                Identifier = "111",
                User = new AppUser()
            };

            var model = new UpdateCustomerRequest
            {
                Email = "new@a.com",
                Identifier = "111"
            };

            _mockCustomerRepository
                .Setup(x => x.GetWithDetails(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(customer);

            _mockUnitOfWork.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

            _mockUserService
                .Setup(x => x.ChangeEmailAsync(model.Email!, customer.UserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            // Act + Assert
            await Assert.ThrowsAsync<EmailChangeFailureException>(
                () => _customerService.UpdateCustomerAsync(id, model, CancellationToken.None)).ConfigureAwait(true);

            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<System.Data.IsolationLevel>()), Times.Once);
            _mockUserService.Verify(x => x.ChangeEmailAsync(model.Email!, customer.UserId, It.IsAny<CancellationToken>()), Times.Once);

            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task UpdateCustomerAsync_WhenPhoneProvidedButChangeFails_ThrowsPhoneChangeFailureException()
        {
            // Arrange
            var id = 10;
            var customer = new Customer
            {
                Id = id,
                UserId = 55,
                Identifier = "111",
                User = new AppUser()
            };

            var model = new UpdateCustomerRequest
            {
                PhoneNumber = "555",
                Identifier = "111"
            };

            _mockCustomerRepository
                .Setup(x => x.GetWithDetails(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(customer);

            _mockUnitOfWork.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

            _mockUserService
                .Setup(x => x.ChangePhoneNumberAsync(model.PhoneNumber!, customer.UserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            // Act + Assert
            await Assert.ThrowsAsync<PhoneChangeFailureException>(
                () => _customerService.UpdateCustomerAsync(id, model, CancellationToken.None)).ConfigureAwait(true);

            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<System.Data.IsolationLevel>()), Times.Once);
            _mockUserService.Verify(x => x.ChangePhoneNumberAsync(model.PhoneNumber!, customer.UserId, It.IsAny<CancellationToken>()), Times.Once);

            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task UpdateCustomerAsync_WhenIdentifierChangedAndNotUnique_ThrowsIdentifierNotUniqueException()
        {
            // Arrange
            var id = 10;
            var customer = new Customer
            {
                Id = id,
                UserId = 55,
                Identifier = "111",
                User = new AppUser()
            };

            var model = new UpdateCustomerRequest
            {
                Identifier = "222"
            };

            _mockCustomerRepository
                .Setup(x => x.GetWithDetails(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(customer);

            _mockUnitOfWork.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<IsolationLevel>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

            _mockCustomerRepository
                .Setup(x => x.ExistsAsync(It.IsAny<Expression<Func<Customer, bool>>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            // Act + Assert
            await Assert.ThrowsAsync<IdentifierNotUniqueException>(
                () => _customerService.UpdateCustomerAsync(id, model, CancellationToken.None)).ConfigureAwait(true);

            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<System.Data.IsolationLevel>()), Times.Once);

            _mockCustomerRepository.Verify(x => x.ExistsAsync(
                It.IsAny<Expression<Func<Customer, bool>>>(),
                It.IsAny<CancellationToken>()), Times.Once);

            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task UpdateCustomerAsync_WhenAllValid_UpdatesSaves()
        {
            // Arrange
            var id = 10;
            var customer = new Customer
            {
                Id = id,
                UserId = 55,
                Identifier = "111",
                FirstName = "Old",
                LastName = "Name",
                User = new AppUser { UserName = "old" }
            };

            var model = new UpdateCustomerRequest
            {
                UserName = "new",
                Email = "new@a.com",
                PhoneNumber = "555",
                Identifier = "111",
            };

            _mockCustomerRepository
                .Setup(x => x.GetWithDetails(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(customer);

            _mockUnitOfWork.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(),It.IsAny<IsolationLevel>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

            _mockUserService
                .Setup(x => x.CheckUserNameAsync(model.UserName!, It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            _mockUserService
                .Setup(x => x.ChangeEmailAsync(model.Email!, customer.UserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            _mockUserService
                .Setup(x => x.ChangePhoneNumberAsync(model.PhoneNumber!, customer.UserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            // Act
            await _customerService.UpdateCustomerAsync(id, model, CancellationToken.None).ConfigureAwait(true);

            // Assert
            Assert.Equal("new", customer.User.UserName);

            _mockUnitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>(), It.IsAny<System.Data.IsolationLevel>()), Times.Once);

            _mockUserService.Verify(x => x.CheckUserNameAsync(model.UserName!, It.IsAny<CancellationToken>()), Times.Once);
            _mockUserService.Verify(x => x.ChangeEmailAsync(model.Email!, customer.UserId, It.IsAny<CancellationToken>()), Times.Once);
            _mockUserService.Verify(x => x.ChangePhoneNumberAsync(model.PhoneNumber!, customer.UserId, It.IsAny<CancellationToken>()), Times.Once);

            _mockCustomerRepository.Verify(x => x.ExistsAsync(It.IsAny<Expression<Func<Customer, bool>>>(), It.IsAny<CancellationToken>()), Times.Never);

            _mockUnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            _mockUnitOfWork.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

    }
}
