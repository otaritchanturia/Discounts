using System.Globalization;
using Discounts.Application.Exceptions;
using Discounts.Application.Exceptions.Auth;
using Discounts.Application.Exceptions.Auth.UpdateFailure;
using Discounts.Application.Models.Auth.Register;
using Discounts.Application.Models.Customer;
using Discounts.Application.Models.Pagination;
using Discounts.Application.Repositories;
using Discounts.Application.Services.Abstractions;
using Discounts.Domain.Entities;
using Discounts.Domain.Enums;
using Mapster;

namespace Discounts.Application.Services.Implementations
{
    public class CustomerService : ICustomerService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IUserService _userService;
        private readonly IUserRepository<Customer> _customerRepository;

        public CustomerService(IUnitOfWork unitOfWork, IUserService userService, IUserRepository<Customer> customerRepository)
        {
            _unitOfWork = unitOfWork;
            _userService = userService;
            _customerRepository = customerRepository;
        }

        public async Task<int> CountCustomers(CancellationToken cancellationToken)
        {
            var result = await _customerRepository.GetTotalCount(cancellationToken).ConfigureAwait(false);

            return result;
        }

        public async Task<PaginatedResult<CustomerDTO>> GetCustomersPaginatedAsync(QueryParameters queryParameters, CancellationToken cancellationToken)
        {
            var result = await _customerRepository.GetPaginatedWithUserAsync(queryParameters, cancellationToken).ConfigureAwait(false);

            return result.Adapt<PaginatedResult<CustomerDTO>>();
        }

        public async Task<CustomerDTO> GetCustomerAsync(int id,CancellationToken cancellationToken)
        {
            var result = await _customerRepository.GetByIdAsync(cancellationToken,id).ConfigureAwait(false);
            if(result == null)
            {
                throw new CustomerNotFoundException(id);
            }

            return result.Adapt<CustomerDTO>();
        }

        public async Task ChangeAccountStatusCustomerAsync(int id,AccountStatus status, CancellationToken cancellationToken, DateTime? blockUntil = null)
        {
            var customerEntity = await _customerRepository.GetByIdAsync(cancellationToken, id).ConfigureAwait(false);
            if (customerEntity == null)
            {
                throw new CustomerNotFoundException(id);
            }

            await _unitOfWork.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                customerEntity.Status = status;
                if(status == AccountStatus.Blocked)
                {
                    await _userService.BlockUserAsync(customerEntity.UserId, cancellationToken, blockUntil).ConfigureAwait(false);
                }
                else
                {
                    await _userService.UnblockUserAsync(customerEntity.UserId, cancellationToken).ConfigureAwait(false);
                }
                await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                await _unitOfWork.CommitTransactionAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (Exception)
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken).ConfigureAwait(false);
                throw;
            }
        }

        public async Task RegisterCustomerAsync(CustomerRegisterModel model, CancellationToken cancellationToken)
        {
            var isIdentifierUnique = await _customerRepository.ExistsAsync(x => x.Identifier == model.Identifier,cancellationToken).ConfigureAwait(false);
            if (isIdentifierUnique)
            {
                throw new IdentifierNotUniqueException(model.Identifier);
            }

            var userEntity = model.Adapt<UserRegisterRequestModel>();
            await _unitOfWork.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                var userId = await _userService.RegisterAsync(userEntity,nameof(Customer), cancellationToken).ConfigureAwait(false);
                var customerEntity = model.Adapt<Customer>();
                customerEntity.Status = AccountStatus.Active;
                customerEntity.UserId = userId;

                await _customerRepository.AddAsync(customerEntity, cancellationToken).ConfigureAwait(false);
                await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                await _userService.AddClaimsAsync(customerEntity.UserId, "ProfileId", customerEntity.Id.ToString(CultureInfo.InvariantCulture)).ConfigureAwait(false);
                await _unitOfWork.CommitTransactionAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (Exception)
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken).ConfigureAwait(false);
                throw;
            }
        }

        public async Task DeleteCustomerAsync(int id,CancellationToken cancellationToken)
        {
            var customerEntity = await _customerRepository.GetByIdAsync(cancellationToken,id).ConfigureAwait(false);
            if (customerEntity == null)
            {
                throw new CustomerNotFoundException(id);
            }

            await _unitOfWork.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                _customerRepository.Delete(customerEntity);
                await _userService.DeleteUserByIdAsync(customerEntity.UserId,cancellationToken).ConfigureAwait(false);
                await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                await _unitOfWork.CommitTransactionAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (Exception)
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken).ConfigureAwait(false);
                throw;
            }
        }

        public async Task UpdateCustomerAsync(int id,UpdateCustomerRequest model,CancellationToken cancellationToken)
        {

            var customerEntity = await _customerRepository.GetWithDetails(id, cancellationToken).ConfigureAwait(false);
            if (customerEntity == null)
            {
                throw new CustomerNotFoundException(id);
            }

            await _unitOfWork.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                if (model.UserName != null)
                {
                    var userNameExists = await _userService.CheckUserNameAsync(model.UserName, cancellationToken).ConfigureAwait(false);
                    if (userNameExists)
                    {
                        throw new UsernameNotUniqueException(model.UserName);
                    }

                    customerEntity.User.UserName = model.UserName;
                }

                if (model.Password != null)
                {
                    var result = await _userService.ChangePasswordAsync(customerEntity.UserId, model.Password, model.NewPassword, cancellationToken).ConfigureAwait(false);
                    if (!result)
                    {
                        throw new PasswordChangeFailureException();
                    }
                }

                if (model.Email != null)
                {
                    var result = await _userService.ChangeEmailAsync(model.Email, customerEntity.UserId, cancellationToken).ConfigureAwait(false);
                    if (!result)
                    {
                        throw new EmailChangeFailureException();
                    }
                }

                if(model.PhoneNumber != null)
                {
                    var result = await _userService.ChangePhoneNumberAsync(model.PhoneNumber, customerEntity.UserId, cancellationToken).ConfigureAwait(false);
                    if (!result)
                    {
                        throw new PhoneChangeFailureException();
                    }
                }

                if(model.Identifier != customerEntity.Identifier)
                {
                    var identifierUnique = await _customerRepository.ExistsAsync(x => x.Identifier == model.Identifier,cancellationToken).ConfigureAwait(false);
                    if (identifierUnique)
                    {
                        throw new IdentifierNotUniqueException(model.Identifier);
                    }
                }

                model.Adapt(customerEntity);
                await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                await _unitOfWork.CommitTransactionAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (Exception)
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken).ConfigureAwait(false);
                throw;
            }
        }
    }
}
