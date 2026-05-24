using Discounts.Application.Exceptions;
using Discounts.Application.Exceptions.Offer;
using Discounts.Application.Exceptions.Purchase;
using Discounts.Application.Exceptions.Reservation;
using Discounts.Application.Models.Pagination;
using Discounts.Application.Models.Purchase;
using Discounts.Application.Repositories;
using Discounts.Application.Services.Abstractions;
using Discounts.Domain.Entities;
using Discounts.Domain.Enums;
using Mapster;

namespace Discounts.Application.Services.Implementations
{
    public class PurchaseService : IPurchaseService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPurchaseRepository _purchaseRepository;
        private readonly IReservationRepository _reservationRepository;
        private readonly IOfferRepository _offerRepository;
        private readonly IUserRepository<Customer> _customerRepository;
        private readonly IUserRepository<Merchant> _merchantRepository;
        private readonly IClock _clock;
        private readonly ICouponCodeGenerator _couponCodeGenerator;
        public PurchaseService(IUnitOfWork unitOfWork, IPurchaseRepository purchaseRepository, IReservationRepository reservationRepository,
            IUserRepository<Customer> customerRepository, IUserRepository<Merchant> merchantRepository,IOfferRepository offerRepository,
            IClock clock,ICouponCodeGenerator couponCodeGenerator)
        {
            _unitOfWork = unitOfWork;
            _purchaseRepository = purchaseRepository;
            _reservationRepository = reservationRepository;
            _customerRepository = customerRepository;
            _merchantRepository = merchantRepository;
            _offerRepository = offerRepository;
            _clock = clock;
            _couponCodeGenerator = couponCodeGenerator;
        }

        public async Task PurchaseFromReservation(int id, int customerId, CancellationToken ct)
        {
            await _unitOfWork.BeginTransactionAsync(ct).ConfigureAwait(false);
            try
            {
                var reservation = await _reservationRepository.GetByIdAsync(ct, id).ConfigureAwait(false);
                if (reservation == null)
                {
                    throw new ReservationNotFoundException(id);
                }
                if (customerId != reservation.CustomerId)
                {
                    throw new ReservationAccessDeniedException();
                }

                var request = reservation.Adapt<CreatePurchaseRequest>();
                await CreatePurchaseCoreAsync(request, reservation.CustomerId, ct).ConfigureAwait(false);
                _reservationRepository.Delete(reservation);

                await _unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
                await _unitOfWork.CommitTransactionAsync(ct).ConfigureAwait(false);
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync(ct).ConfigureAwait(false);
                throw;
            }
        }

        public async Task<PaginatedResult<PurchaseDTO>> GetPurchasesAsync(CancellationToken cancellationToken, int page = 1, int pageSize = 10)
        {
            var result = await _purchaseRepository.GetAllWithDetailsPaginatedAsync(page,pageSize,cancellationToken).ConfigureAwait(false);

            return result.Adapt<PaginatedResult<PurchaseDTO>>();
        }

        public async Task<PaginatedResult<PurchaseDTO>> GetPurchasesByCustomerAsync(int id, QueryParameters queryParameters,CancellationToken cancellationToken)
        {
            var result = await _purchaseRepository.GetAllByConditionWithSearchPaginatedAsync(x=> x.CustomerId == id,queryParameters,cancellationToken).ConfigureAwait(false);
            return result.Adapt<PaginatedResult<PurchaseDTO>>();
        }

        public async Task<PaginatedResult<PurchaseDTO>> GetPurchasesByMerchantWithDetailsAsync(int merchantId, QueryParameters queryParameters, CancellationToken cancellationToken)
        {
            var result = await _purchaseRepository.GetAllByConditionWithSearchPaginatedAsync(x => x.Offer.MerchantId == merchantId,queryParameters, cancellationToken).ConfigureAwait(false);

            return result.Adapt<PaginatedResult<PurchaseDTO>>();
        }

        public async Task<PurchaseDTO> GetPurchaseWithDetailsAsync(int id,CancellationToken cancellationToken)
        {
            var result = await _purchaseRepository.GetByIdWithDetailsAsync(id, cancellationToken).ConfigureAwait(false);
            if(result == null)
            {
                throw new PurchaseNotFoundException(id);
            }

            return result.Adapt<PurchaseDTO>();
        }
        public async Task<PurchaseDTO> CreatePurchaseAsync(CreatePurchaseRequest model, int customerId, CancellationToken ct)
        {

            await _unitOfWork.BeginTransactionAsync(ct).ConfigureAwait(false);
            try
            {

                var dto = await CreatePurchaseCoreAsync(model, customerId, ct).ConfigureAwait(false);
                await _unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
                await _unitOfWork.CommitTransactionAsync(ct).ConfigureAwait(false);

                return dto;
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync(ct).ConfigureAwait(false);
                throw;
            }
        }

        private async Task<PurchaseDTO> CreatePurchaseCoreAsync(CreatePurchaseRequest model, int customerId, CancellationToken cancellationToken)
        {
            var purchase = model.Adapt<Purchase>();
            purchase.CouponCode = _couponCodeGenerator.Generate();
            purchase.PurchaseDate = _clock.UtcNow;
            purchase.CustomerId = customerId;
            
            var offer = await _offerRepository.GetByIdAsync(cancellationToken, model.OfferId).ConfigureAwait(false);
            if (offer == null)
            {
                throw new OfferNotFoundException(model.OfferId);
            }

            if (offer.Status != OfferStatus.Approved)
            {
                throw new OfferNotApprovedException();
            }

            var offerIsAvailable = await _offerRepository.TryDecrementQuantityAsync(model.OfferId, model.Quantity, cancellationToken).ConfigureAwait(false);
            if (!offerIsAvailable)
            {
                throw new InsufficientOfferQuantityException();
            }
            var customer = await _customerRepository.GetByIdAsync(cancellationToken, customerId).ConfigureAwait(false);
            if(customer == null)
            {
                throw new CustomerNotFoundException(customerId);
            }

            purchase.PurchaseTotal = offer.DiscountedPrice * model.Quantity;
            var balanceIsSufficient = await _customerRepository.TryDecrementBalanceAsync(customerId,purchase.PurchaseTotal,cancellationToken).ConfigureAwait(false);
            if (!balanceIsSufficient)
            {
                throw new InsufficientBalanceException();
            }

            var merchant = await _merchantRepository.GetByIdAsync(cancellationToken, offer.MerchantId).ConfigureAwait(false);
            if(merchant == null)
            {
                throw new MerchantNotFoundException(offer.MerchantId);
            }

            customer.Balance -= purchase.PurchaseTotal;
            merchant.Balance += purchase.PurchaseTotal;

            await _purchaseRepository.AddAsync(purchase, cancellationToken).ConfigureAwait(false);

            return purchase.Adapt<PurchaseDTO>();
        }

        public async Task DeletePurchaseAsync(int id,CancellationToken cancellationToken)
        {
            var purchaseEntity = await _purchaseRepository.GetByIdAsync(cancellationToken, id).ConfigureAwait(false);
            if(purchaseEntity == null)
            {
                throw new PurchaseNotFoundException(id);
            }

            var offerEntity = await _offerRepository.GetByIdAsync(cancellationToken, purchaseEntity.OfferId).ConfigureAwait(false);
            if (offerEntity == null)
            {
                throw new OfferNotFoundException(purchaseEntity.OfferId);
            }
            if(offerEntity.Status == OfferStatus.Expired)
            {

                throw new OfferNotInStateOfReturnException();
            }

            var daysUntilEnd = (offerEntity.EndDate - _clock.UtcNow).TotalDays;
            if (daysUntilEnd <= 7)
            {

                throw new PurchaseReturnPolicyException();
            }

            var customerEntity = await _customerRepository.GetByIdAsync(cancellationToken,purchaseEntity.CustomerId).ConfigureAwait(false);
            if (customerEntity == null)
            {

                throw new CustomerNotFoundException(purchaseEntity.CustomerId);
            }

            var merchantEntity = await _merchantRepository.GetByIdAsync(cancellationToken, offerEntity.MerchantId).ConfigureAwait(false);
            if (merchantEntity == null)
            {

                throw new MerchantNotFoundException(offerEntity.MerchantId);
            }

            merchantEntity.Balance -= purchaseEntity.PurchaseTotal;
            customerEntity.Balance += purchaseEntity.PurchaseTotal;
            offerEntity.Quantity += purchaseEntity.Quantity;
            _purchaseRepository.Delete(purchaseEntity);
            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
    }
}
