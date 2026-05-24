using System.Globalization;
using Discounts.Application.Exceptions;
using Discounts.Application.Exceptions.Auth;
using Discounts.Application.Exceptions.Auth.UpdateFailure;
using Discounts.Application.Exceptions.Offer;
using Discounts.Application.Models.Auth.Register;
using Discounts.Application.Models.Merchant;
using Discounts.Application.Models.Pagination;
using Discounts.Application.Repositories;
using Discounts.Application.Services.Abstractions;
using Discounts.Domain.Entities;
using Discounts.Domain.Enums;
using Mapster;

namespace Discounts.Application.Services.Implementations
{
    public class MerchantService : IMerchantService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IUserService _userService;
        private readonly IUserRepository<Merchant> _merchantRepository;

        public MerchantService(IUnitOfWork unitOfWork, IUserService userService, IUserRepository<Merchant> merchantRepository)
        {
            _unitOfWork = unitOfWork;
            _userService = userService;
            _merchantRepository = merchantRepository;
        }

        public async Task<IEnumerable<MerchantDTO>> GetMerchantsAsync(CancellationToken cancellationToken)
        {
            var result = await _merchantRepository.GetAllWithDetails(cancellationToken).ConfigureAwait(false);

            return result.Adapt<List<MerchantDTO>>();
        }

        public async Task<int> CountMerchants(CancellationToken cancellationToken)
        {
            var result = await _merchantRepository.GetTotalCount(cancellationToken).ConfigureAwait(false);

            return result;
        }

        public async Task<MerchantDTO> GetMerchantAsync(int id, CancellationToken cancellationToken)
        {
            var result = await _merchantRepository.GetByIdAsync(cancellationToken, id).ConfigureAwait(false);
            if (result == null)
            {
                throw new MerchantNotFoundException(id);
            }

            return result.Adapt<MerchantDTO>();
        }

        public async Task<PaginatedResult<MerchantDTO>> GetMerchantsPaginatedAsync(QueryParameters queryParameters, CancellationToken cancellationToken)
        {
            var result = await _merchantRepository.GetPaginatedWithUserAsync(queryParameters, cancellationToken).ConfigureAwait(false);

            return result.Adapt<PaginatedResult<MerchantDTO>>();
        }

        public async Task DeleteMerchantAsync(int id, CancellationToken cancellationToken)
        {
            var merchantEntity = await _merchantRepository.GetWithAllDetails( id,cancellationToken).ConfigureAwait(false);
            if (merchantEntity == null)
            {
                throw new MerchantNotFoundException(id);
            }

            if (merchantEntity.Offers.Any(x => x.Status == OfferStatus.Approved || x.Status == OfferStatus.Pending))
            {
                throw new MerchantHasOngoingOfferException("Can't delete merchant because of ongoing offer, Delete Offers + Purchases or block it");
            }

            await _unitOfWork.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                _merchantRepository.Delete(merchantEntity);
                await _userService.DeleteUserByIdAsync(merchantEntity.UserId, cancellationToken).ConfigureAwait(false);
                await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                await _unitOfWork.CommitTransactionAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (Exception)
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken).ConfigureAwait(false);
                throw;
            }
        }

        public async Task RegisterMerchantAsync(MerchantRegisterModel model, CancellationToken cancellationToken)
        {
            var isCompanyNameUnique = await _merchantRepository.ExistsAsync(x => x.CompanyName == model.CompanyName, cancellationToken).ConfigureAwait(false);
            if (isCompanyNameUnique)
            {
                throw new CompanyNameNotUniqueException(model.CompanyName);
            }

            var userEntity = model.Adapt<UserRegisterRequestModel>();
            await _unitOfWork.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                var userId = await _userService.RegisterAsync(userEntity, nameof(Merchant),cancellationToken).ConfigureAwait(false);
                var merchantEntity = model.Adapt<Merchant>();
                merchantEntity.Status = AccountStatus.Active;
                merchantEntity.UserId = userId;

                await _merchantRepository.AddAsync(merchantEntity, cancellationToken).ConfigureAwait(false);
                await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                await _userService.AddClaimsAsync(merchantEntity.UserId,"ProfileId",merchantEntity.Id.ToString(CultureInfo.InvariantCulture)).ConfigureAwait(false);
                await _unitOfWork.CommitTransactionAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (Exception)
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken).ConfigureAwait(false);
                throw;
            }
        }

        public async Task UpdateMerchantAsync(int id, UpdateMerchantRequest model, CancellationToken cancellationToken)
        {
            var merchantEntity = await _merchantRepository.GetWithDetails(id, cancellationToken).ConfigureAwait(false);
            if (merchantEntity == null)
            {
                throw new MerchantNotFoundException(id);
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

                    merchantEntity.User.UserName = model.UserName;
                }

                if (model.Password != null)
                {
                    var result = await _userService.ChangePasswordAsync(merchantEntity.UserId, model.Password, model.NewPassword, cancellationToken).ConfigureAwait(false);
                    if (!result)
                    {
                        throw new PasswordChangeFailureException();
                    }
                }

                if (model.Email != null)
                {
                    var result = await _userService.ChangeEmailAsync(model.Email, merchantEntity.UserId, cancellationToken).ConfigureAwait(false);
                    if (!result)
                    {
                        throw new EmailChangeFailureException();
                    }
                }

                if (model.PhoneNumber != null)
                {
                    var result = await _userService.ChangePhoneNumberAsync(model.PhoneNumber, merchantEntity.UserId, cancellationToken).ConfigureAwait(false);
                    if (!result)
                    {
                        throw new PhoneChangeFailureException();
                    }
                }

                if(model.CompanyName != merchantEntity.CompanyName)
                {
                    var comapnyNameExists = await _merchantRepository.ExistsAsync(x => x.CompanyName == model.CompanyName,cancellationToken).ConfigureAwait(false);
                    if (comapnyNameExists)
                    {
                        throw new CompanyNameNotUniqueException(model.CompanyName);
                    }
                }

                model.Adapt(merchantEntity);
                await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                await _unitOfWork.CommitTransactionAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (Exception)
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken).ConfigureAwait(false);
                throw;
            }
        }

        public async Task ChangeAccountStatusCustomerAsync(int id, AccountStatus status, CancellationToken cancellationToken, DateTime? blockUntil = null)
        {
            var merchantEntity = await _merchantRepository.GetByIdAsync(cancellationToken, id).ConfigureAwait(false);
            if (merchantEntity == null)
            {
                throw new MerchantNotFoundException(id);
            }

            await _unitOfWork.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                merchantEntity.Status = status;
                if (status == AccountStatus.Blocked)
                {
                    await _userService.BlockUserAsync(merchantEntity.UserId, cancellationToken, blockUntil).ConfigureAwait(false);
                }
                else
                {
                    await _userService.UnblockUserAsync(merchantEntity.UserId, cancellationToken).ConfigureAwait(false);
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
    }
}
