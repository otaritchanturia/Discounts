using System.Linq.Expressions;
using Discounts.Application.Models.Pagination;
using Discounts.Domain.Entities;

namespace Discounts.Application.Repositories
{
    public interface IReservationRepository
    {
        Task<List<Reservation>> GetAllAsync(CancellationToken cancellationToken);
        Task<List<Reservation>> GetByConditionAsync(Expression<Func<Reservation, bool>> expression, CancellationToken cancellationToken);
        void Delete(Reservation entity);
        Task<Reservation> AddAsync(Reservation entity, CancellationToken cancellationToken);
        Reservation Update(Reservation entity);
        ValueTask<Reservation?> GetByIdAsync(CancellationToken cancellationToken, params object[] key);
        Task<List<Reservation>> GetAllWithDetails(CancellationToken cancellationToken);
        Task<Reservation?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken);
        Task<List<Reservation>> GetAllByConditionWithDetails(Expression<Func<Reservation, bool>> predicate, CancellationToken cancellationToken);
        Task<PaginatedResult<Reservation>> GetReservationsByCustomerPaginatedAsync(int id, int page, int pageSize, CancellationToken cancellationToken);
    }
}
