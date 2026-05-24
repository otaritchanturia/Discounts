using Discounts.Domain.Entities;

namespace Discounts.Application.Repositories
{
    public interface IGlobalSettingsRepository
    {
        Task<List<GlobalSettings>> GetAllAsync(CancellationToken cancellationToken);
        GlobalSettings Update(GlobalSettings entity);
        ValueTask<GlobalSettings?> GetByIdAsync(CancellationToken cancellationToken, params object[] key);
    }
}
