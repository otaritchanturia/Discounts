using Discounts.Application.Repositories;
using Discounts.Domain.Entities;
using Discounts.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Discounts.Infrastructure.Repositories
{
    public class MerchantRepository : UserRepository<Merchant>, IUserRepository<Merchant>
    {

        public MerchantRepository(DiscountsContext context) : base(context) { }

        public Task<Merchant?> GetWithAllDetails(int id, CancellationToken cancellationToken)
        {
            return _dbSet
                .Include(x => x.User)
                .Include(x => x.Offers)
                .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        }

        public async Task<bool> TryDecrementBalanceAsync(int id, decimal amount, CancellationToken cancellationToken)
        {
            var affected = await _context.Database.ExecuteSqlInterpolatedAsync($@"
                UPDATE Merchants
                SET Balance = Balance - {amount}
                WHERE Id = {id}
                AND Balance >= {amount}", cancellationToken).ConfigureAwait(false);

            return affected == 1;
        }
    }
}
