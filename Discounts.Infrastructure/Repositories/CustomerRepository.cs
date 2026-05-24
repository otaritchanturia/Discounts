using Discounts.Application.Repositories;
using Discounts.Domain.Entities;
using Discounts.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Discounts.Infrastructure.Repositories
{
    public class CustomerRepository : UserRepository<Customer>, IUserRepository<Customer>
    {
        public CustomerRepository(DiscountsContext context) : base(context){}

        public Task<Customer?> GetWithAllDetails(int id, CancellationToken cancellationToken)
        {
            return _dbSet
                .Include(x => x.User)
                .Include(x => x.Purchases)
                .Include(x => x.Reservations)
                .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        }

        public async Task<bool> TryDecrementBalanceAsync(int customerId,decimal amount,CancellationToken cancellationToken)
        {
            var affected = await _context.Database.ExecuteSqlInterpolatedAsync($@"
                UPDATE Customers
                SET Balance = Balance - {amount}
                WHERE Id = {customerId}
                AND Balance >= {amount}",cancellationToken).ConfigureAwait(false);

            return affected == 1;
        }
    }
}
