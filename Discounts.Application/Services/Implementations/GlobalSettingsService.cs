using Discounts.Application.Exceptions;
using Discounts.Application.Models.GlobalSettings;
using Discounts.Application.Repositories;
using Discounts.Application.Services.Abstractions;
using Mapster;
using Microsoft.Extensions.Caching.Memory;

namespace Discounts.Application.Services.Implementations
{
    public class GlobalSettingsService : IGlobalSettingsService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IGlobalSettingsRepository _globalSettingsRepository;
        private readonly IMemoryCache _memoryCache;
        private const string CACHE_KEY = "GlobalSettings";

        public GlobalSettingsService(IUnitOfWork unitOfWork, IMemoryCache memoryCache, IGlobalSettingsRepository globalSettingsRepository)
        {
            _unitOfWork = unitOfWork;
            _memoryCache = memoryCache;
            _globalSettingsRepository = globalSettingsRepository;
        }

        private async Task<Dictionary<string, string>> GetSettingsDictionaryAsync(CancellationToken cancellationToken)
        {
            if (_memoryCache.TryGetValue(CACHE_KEY, out Dictionary<string, string>? cached) && cached != null)
            {
                return cached;
            }

            var settings = await _globalSettingsRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
            var dict = settings.ToDictionary(s => s.Key, s => s.Value);
            _memoryCache.Set(CACHE_KEY, dict, TimeSpan.FromMinutes(30));

            return dict;
        }

        public async Task<IEnumerable<GlobalSettingsDto>> GetAllAsync(CancellationToken cancellationToken)
        {
            var result = await _globalSettingsRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);

            var resultDTO = result.Adapt<List<GlobalSettingsDto>>();
            return resultDTO;
        }

        public async Task<GlobalSettingsDto?> GetByIdAsync(int id, CancellationToken cancellationToken)
        {
            var result = await _globalSettingsRepository.GetByIdAsync(cancellationToken, id).ConfigureAwait(false);

            if (result == null)
            {
                throw new GlobalSettingsNotFoundException(id);
            }

            var resultDTO = result.Adapt<GlobalSettingsDto>();
            return resultDTO;
        }

        public async Task<GlobalSettingsDto> UpdateAsync(int id, string newValue, CancellationToken cancellationToken)
        {
            var result = await _globalSettingsRepository.GetByIdAsync(cancellationToken, id).ConfigureAwait(false);

            if (result == null)
            {
                throw new GlobalSettingsNotFoundException(id);
            }

            result.Value = newValue;

            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            return result.Adapt<GlobalSettingsDto>();
        }

        public async Task<int> GetReservationLimitMinutesAsync(CancellationToken cancellationToken)
        {
            var dict = await GetSettingsDictionaryAsync(cancellationToken).ConfigureAwait(false);
            return dict.TryGetValue("ReservationLimitMinutes", out var value) && int.TryParse(value, out var result) ? result : 30;
        }

        public async Task<int> GetMerchantEditLimitHoursAsync(CancellationToken cancellationToken)
        {
            var dict = await GetSettingsDictionaryAsync(cancellationToken).ConfigureAwait(false);
            return dict.TryGetValue("MerchantEditLimitHours", out var value) && int.TryParse(value, out var result) ? result : 24;
        }
    }
}
