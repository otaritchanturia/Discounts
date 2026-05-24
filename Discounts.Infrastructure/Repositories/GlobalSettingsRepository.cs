using Discounts.Application.Repositories;
using Discounts.Domain.Entities;
using Discounts.Persistence.Context;

namespace Discounts.Infrastructure.Repositories
{
    public class GlobalSettingsRepository : BaseRepository<GlobalSettings>, IGlobalSettingsRepository
    {
        public GlobalSettingsRepository(DiscountsContext context) : base(context)
        {
        }
    }
}