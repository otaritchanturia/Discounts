using Discounts.Application.Models.Pagination;
using Discounts.Application.Models.Reservation;

namespace Discounts.Application.Services.Abstractions
{
    public interface IReservationService
    {
        Task<IEnumerable<ReservationDTO>> GetReservationsWithDetailsAsync(CancellationToken cancellationToken);
        Task<ReservationDTO?> GetReservationWithDetailsAsync(int id, CancellationToken cancellationToken);
        Task<ReservationDTO> CreateReservationAsync(int customerId,CreateReservationRequest model, CancellationToken cancellationToken);
        Task DeleteReservationAsync(int id, CancellationToken cancellationToken);
        Task<int> CleanReservationsAsync(CancellationToken cancellationToken);
        Task<PaginatedResult<ReservationDTO>> GetReservationsByCustomerPaginatedAsync(int id, CancellationToken cancellationToken, int page = 1, int pageSize = 10);
    }
}
