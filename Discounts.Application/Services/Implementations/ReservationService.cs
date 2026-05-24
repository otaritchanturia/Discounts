using Discounts.Application.Exceptions;
using Discounts.Application.Exceptions.Offer;
using Discounts.Application.Exceptions.Reservation;
using Discounts.Application.Models.Pagination;
using Discounts.Application.Models.Reservation;
using Discounts.Application.Repositories;
using Discounts.Application.Services.Abstractions;
using Discounts.Domain.Entities;
using Mapster;

namespace Discounts.Application.Services.Implementations
{
    public class ReservationService : IReservationService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IGlobalSettingsService _globalSettingsService;
        private readonly IReservationRepository _reservationRepository;
        private readonly IOfferRepository _offerRepository;
        private readonly IUserRepository<Customer> _customerRepository;
        private readonly IClock _clock;

        public ReservationService(IUnitOfWork unitOfWork, IGlobalSettingsService globalSettingsService, IReservationRepository reservationRepository,
            IOfferRepository offerRepository, IUserRepository<Customer> customerRepository, IClock clock)
        {
            _unitOfWork = unitOfWork;
            _globalSettingsService = globalSettingsService;
            _reservationRepository = reservationRepository;
            _offerRepository = offerRepository;
            _customerRepository = customerRepository;
            _clock = clock;
        }

        public async Task<PaginatedResult<ReservationDTO>> GetReservationsByCustomerPaginatedAsync(int id, CancellationToken cancellationToken, int page = 1, int pageSize = 10)
        {
            var result = await _reservationRepository.GetReservationsByCustomerPaginatedAsync(id,page,pageSize, cancellationToken).ConfigureAwait(false);

            return result.Adapt<PaginatedResult<ReservationDTO>>();
        }

        public async Task<IEnumerable<ReservationDTO>> GetReservationsWithDetailsAsync(CancellationToken cancellationToken)
        {
            var result = await _reservationRepository.GetAllWithDetails(cancellationToken).ConfigureAwait(false);

            return result.Adapt<List<ReservationDTO>>();
        }

        public async Task<ReservationDTO?> GetReservationWithDetailsAsync(int id, CancellationToken cancellationToken)
        {
            var result = await _reservationRepository.GetByIdWithDetailsAsync(id, cancellationToken).ConfigureAwait(false);
            if (result == null)
            {
                throw new ReservationNotFoundException(id);
            }

            return result.Adapt<ReservationDTO?>();
        }

        public async Task<ReservationDTO> CreateReservationAsync(int customerId, CreateReservationRequest model, CancellationToken cancellationToken)
        {
            var customerEntity = await _customerRepository.GetByIdAsync(cancellationToken, customerId).ConfigureAwait(false);
            if (customerEntity == null)
            {
                throw new CustomerNotFoundException(customerId);
            }

            await _unitOfWork.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                var reservationEntity = model.Adapt<Reservation>();
                var offerEntity = await _offerRepository.GetByIdAsync(cancellationToken, model.OfferId).ConfigureAwait(false);
                if (offerEntity == null)
                {
                    throw new OfferNotFoundException(model.OfferId);
                }

                var offerIsAvailable = await _offerRepository.TryDecrementQuantityAsync(model.OfferId, model.Quantity,cancellationToken).ConfigureAwait(false);
                if (!offerIsAvailable)
                {
                    throw new InsufficientOfferQuantityException();
                }

                reservationEntity.OfferId = offerEntity.Id;
                reservationEntity.CustomerId = customerEntity.Id;
                reservationEntity.ReservedAt = _clock.UtcNow;
                reservationEntity.PurchaseTotal = model.Quantity * offerEntity.DiscountedPrice;
                var reservationLimitMinutes = await _globalSettingsService.GetReservationLimitMinutesAsync(cancellationToken).ConfigureAwait(false);
                reservationEntity.ExpiresAt = _clock.UtcNow.AddMinutes(reservationLimitMinutes);
                await _reservationRepository.AddAsync(reservationEntity, cancellationToken).ConfigureAwait(false);
                await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

                await _unitOfWork.CommitTransactionAsync(cancellationToken).ConfigureAwait(false);

                return reservationEntity.Adapt<ReservationDTO>();
            }catch(Exception)
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken).ConfigureAwait(false);
                throw;
            }
        }

        public async Task DeleteReservationAsync(int id, CancellationToken cancellationToken)
        {

            var reservationEntity = await _reservationRepository.GetByIdWithDetailsAsync(id, cancellationToken).ConfigureAwait(false);
            if (reservationEntity == null)
            {
                throw new ReservationNotFoundException(id);
            }

            reservationEntity.Offer.Quantity += reservationEntity.Quantity;
            _reservationRepository.Delete(reservationEntity);
            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        public async Task<int> CleanReservationsAsync(CancellationToken cancellationToken)
        {
            var activeReservations = await _reservationRepository.GetAllByConditionWithDetails(x => !x.IsCompleted && x.ExpiresAt <= _clock.UtcNow, cancellationToken).ConfigureAwait(false);

            if (!activeReservations.Any())
            {
                return 0;
            }

            foreach (var reservation in activeReservations)
            {
                if (reservation.Offer != null)
                {
                    reservation.Offer.Quantity += reservation.Quantity;
                }

                _reservationRepository.Delete(reservation);              
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return activeReservations.Count;
        }

    }
}
