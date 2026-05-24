using Discounts.Application.Exceptions;
using Discounts.Application.Exceptions.Category;
using Discounts.Application.Exceptions.Offer;
using Discounts.Application.Models.Offer;
using Discounts.Application.Models.Pagination;
using Discounts.Application.Repositories;
using Discounts.Application.Services.Abstractions;
using Discounts.Domain.Entities;
using Discounts.Domain.Enums;
using Mapster;

namespace Discounts.Application.Services.Implementations
{
    public class OfferService : IOfferService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IGlobalSettingsService _globalSettingsService;
        private readonly IOfferRepository _offerRepository;
        private readonly ICategoryRepository _categoryRepository;
        private readonly IUserRepository<Merchant> _merchantRepository;
        private readonly IClock _clock;

        public OfferService(IUnitOfWork unitOfWork,IGlobalSettingsService globalSettingsService, IOfferRepository offerRepository, ICategoryRepository categoryRepository, IUserRepository<Merchant> merchantRepository, IClock clock)
        {
            _unitOfWork = unitOfWork;
            _globalSettingsService = globalSettingsService;
            _offerRepository = offerRepository;
            _categoryRepository = categoryRepository;
            _merchantRepository = merchantRepository;
            _clock = clock;
        }

        public async Task<PaginatedResult<OfferDTO>> GetAllOfferWithDetailsAsync(QueryParameters queryParameters, CancellationToken cancellationToken)
        {
            var result = await _offerRepository.GetByConditionPaginatedOffersAsync(_ => true,queryParameters,cancellationToken).ConfigureAwait(false);

            return result.Adapt<PaginatedResult<OfferDTO>>();
        }

        public async Task<PaginatedResult<OfferDTO>> GetOffersWithStatusWithSearchPaginatedAsync(QueryParameters queryParameters, List<int> categoryIds,int? minPrice,int? maxPrice,OfferStatus status, bool? ascending, CancellationToken cancellationToken)
        {
            var min = minPrice ?? 0;
            var max = maxPrice ?? 10000;

            if (min > max) (min, max) = (max, min);

            var result = await _offerRepository.GetOffersByStatusWithSearchPaginatedAsync(queryParameters, min, max, ascending,status, categoryIds,cancellationToken).ConfigureAwait(false);

            return result.Adapt<PaginatedResult<OfferDTO>>();
        }

        public async Task<PaginatedResult<OfferDTO>> GetOffersByMerchantIdWithSearchSortingWithDetailsPaginatedAsync(int merchantId, QueryParameters queryParameters, CancellationToken cancellationToken)
        {

            var result = await _offerRepository.GetByConditionPaginatedOffersAsync(x => x.MerchantId == merchantId, queryParameters, cancellationToken).ConfigureAwait(false);
            return result.Adapt<PaginatedResult<OfferDTO>>();
        }

        public async Task<PaginatedResult<OfferDTO>> GetPendingOffersPaginatedAsync(QueryParameters queryParameters, CancellationToken cancellationToken)
        {
            var result = await _offerRepository.GetByConditionPaginatedOffersAsync(x => x.Status == OfferStatus.Pending,queryParameters, cancellationToken).ConfigureAwait(false);

            return result.Adapt<PaginatedResult<OfferDTO>>();
        }

        public async Task<int> CountOffers(CancellationToken cancellationToken)
        {
            var result = await _offerRepository.GetTotalCount(cancellationToken).ConfigureAwait(false);

            return result;
        }

        public async Task<OfferDTO> GetOfferWithDetailsAsync(int id, CancellationToken cancellationToken)
        {
            var result = await _offerRepository.GetWithDetailsAsync(id, cancellationToken).ConfigureAwait(false);
            if(result == null)
            {
                throw new OfferNotFoundException(id);
            }

            return result.Adapt<OfferDTO>();
        }

        public async Task DeleteOfferAsync(int id, CancellationToken cancellationToken)
        {
            var result = await _offerRepository.GetByIdAsync(cancellationToken,id).ConfigureAwait(false);
            if(result == null)
            {
                throw new OfferNotFoundException(id);
            }

            if(result.Status != OfferStatus.Rejected && result.Status != OfferStatus.Pending)
            {
                throw new OfferEditWindowExpiredException();
            }

            _offerRepository.Delete(result);
            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        public async Task<OfferDTO> CreateOfferAsync(int merchantId,CreateOfferRequest model,CancellationToken cancellationToken)
        {
            var offerEntity = model.Adapt<Offer>();
            offerEntity.CreatedAt = _clock.UtcNow;
            offerEntity.Status = OfferStatus.Pending;
            var categories = await _categoryRepository.GetByIdsAsync(model.CategoryIds,cancellationToken).ConfigureAwait(false);
            var merchantEntity = await _merchantRepository.GetByIdAsync(cancellationToken, merchantId).ConfigureAwait(false);
            if(merchantEntity == null)
            {
                throw new MerchantNotFoundException(merchantId);
            }

            offerEntity.MerchantId = merchantId;
            if (model.CategoryIds.Count != categories.Count)
            {
                var missingIds = model.CategoryIds.Except(categories.Select(c => c.Id));
                throw new CategoryNotFoundException($"Categories not found: {string.Join(", ", missingIds)}");
            }

            offerEntity.Categories = categories;
            await _offerRepository.AddAsync(offerEntity,cancellationToken).ConfigureAwait(false);
            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            return offerEntity.Adapt<OfferDTO>();
        }

        public async Task<OfferDTO> UpdateOfferAsync(int id,int merchantId, UpdateOfferRequest model,CancellationToken cancellationToken)
        {
            var offerEntity = await _offerRepository.GetWithDetailsAsync(id, cancellationToken).ConfigureAwait(false);
            if(offerEntity == null)
            {
                throw new OfferNotFoundException(id);
            }

            if(offerEntity.MerchantId != merchantId)
            {
                throw new OfferAccessDeniedException();
            }

            var editLimitHours = await _globalSettingsService.GetMerchantEditLimitHoursAsync(cancellationToken).ConfigureAwait(false);
            if ((_clock.UtcNow - offerEntity.CreatedAt).TotalHours > editLimitHours)
            {
                throw new OfferEditWindowExpiredException();
            }

            if (offerEntity.Status == OfferStatus.Expired || offerEntity.Status == OfferStatus.Rejected)
            {
                throw new InvalidOfferException("Offer either expired or rejected");
            }

            if(model.CategoryIds != null)
            {
                var categories = await _categoryRepository.GetByIdsAsync(model.CategoryIds, cancellationToken).ConfigureAwait(false);
                if (model.CategoryIds.Count != categories.Count)
                {
                    var missingIds = model.CategoryIds.Except(categories.Select(c => c.Id));
                    throw new CategoryNotFoundException($"Categories not found: {string.Join(", ", missingIds)}");
                }
                offerEntity.Categories = categories;
            }

            model.Adapt(offerEntity);
            offerEntity.UpdatedAt = _clock.UtcNow;

            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return offerEntity.Adapt<OfferDTO>();
        }

        public async Task<int> CleanExpiredOffers(CancellationToken cancellationToken)
        {
            var expiredOffers = await _offerRepository.GetAllTrackedByConditionAsync(
                x => x.Status == OfferStatus.Approved && x.EndDate <= _clock.UtcNow,
                cancellationToken).ConfigureAwait(false);

            if (expiredOffers.Count == 0)
            {
                return 0;
            }

            foreach (var offer in expiredOffers)
            {
                offer.Status = OfferStatus.Expired;
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return expiredOffers.Count;
        }

        public async Task ChangeOfferStatusAsync(int id, OfferStatus status, CancellationToken cancellationToken)
        {
            var offerEntity = await _offerRepository.GetByIdAsync(cancellationToken, id).ConfigureAwait(false);
            if(offerEntity == null)
            {
                throw new OfferNotFoundException(id);
            }

            offerEntity.Status = status;
            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        public async Task<OfferStatisticsDto> GenerateOfferStatisticsAsync(int id, CancellationToken cancellationToken)
        {
            var result = await _offerRepository.GenerateOfferStatisticsAsync(id,cancellationToken).ConfigureAwait(false);

            return result;
        }
    }
}
