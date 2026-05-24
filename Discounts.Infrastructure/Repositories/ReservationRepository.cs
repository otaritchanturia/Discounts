using System.Linq.Expressions;
using Discounts.Application.Models.Pagination;
using Discounts.Application.Repositories;
using Discounts.Domain.Entities;
using Discounts.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Discounts.Infrastructure.Repositories
{
    public class ReservationRepository : BaseRepository<Reservation>, IReservationRepository
    {
        public ReservationRepository(DiscountsContext context) : base(context){}

        public Task<List<Reservation>> GetAllWithDetails(CancellationToken cancellationToken)
        {
            return _dbSet
                .AsNoTracking()
                .Include(x => x.Offer)
                .ThenInclude(x => x.Categories)
                .Include(x => x.Customer)
                .ToListAsync(cancellationToken);
        }

        public Task<List<Reservation>> GetAllByConditionWithDetails(Expression<Func<Reservation, bool>> predicate,CancellationToken cancellationToken)
        {
            return _dbSet
                .Include(x => x.Offer)
                .ThenInclude(x => x.Categories)
                .Include(x => x.Customer)
                .Where(predicate)
                .ToListAsync(cancellationToken);
        }

        public Task<Reservation?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken)
        {
            return _dbSet
                .Include(x => x.Customer)
                .Include(x => x.Offer)
                .ThenInclude(x => x.Categories)
                .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        }

        public async Task<PaginatedResult<Reservation>> GetReservationsByCustomerPaginatedAsync(int id,int page,int pageSize,CancellationToken cancellationToken)
        {
            var query = _dbSet
                .AsNoTracking()
                .Where(x => x.CustomerId == id && x.IsCompleted == false)
                .Include(x => x.Customer)
                .Include(x => x.Offer);

              var entities = await query
                .Skip(((page - 1) * pageSize))
                .Take(pageSize)
                .ToListAsync(cancellationToken).ConfigureAwait(false);

            var totalCount = await query.CountAsync(cancellationToken).ConfigureAwait(false);

            var result = new PaginatedResult<Reservation>()
            {
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                CurrentItems = entities.Count,
                Items = entities
            };

            return result;
        }
    }
}
