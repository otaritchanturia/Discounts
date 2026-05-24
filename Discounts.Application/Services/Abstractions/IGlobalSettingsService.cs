using Discounts.Application.Models.GlobalSettings;
using Discounts.Domain.Entities;

namespace Discounts.Application.Services.Abstractions
{
    public interface IGlobalSettingsService
    {
        Task<IEnumerable<GlobalSettingsDto>> GetAllAsync(CancellationToken cancellationToken);
        Task<GlobalSettingsDto?> GetByIdAsync(int id,CancellationToken cancellationToken);
        Task<GlobalSettingsDto> UpdateAsync(int id, string newValue, CancellationToken cancellationToken);
        Task<int> GetReservationLimitMinutesAsync(CancellationToken cancellationToken);
        Task<int> GetMerchantEditLimitHoursAsync(CancellationToken cancellationToken);
    }
}
