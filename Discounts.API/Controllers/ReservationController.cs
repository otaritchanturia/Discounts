using Asp.Versioning;
using Discounts.Application.Models.Pagination;
using Discounts.Application.Models.Reservation;
using Discounts.Application.Services.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Discounts.API.Controllers
{
    /// <summary>
    /// Manages reservation operations such as creating and admin browsing.
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    [ApiVersion("2.0")]
    [Produces("application/json")]
    public class ReservationController : ControllerBase
    {
        private readonly IReservationService _reservationService;

        private int CustomerId
        {
            get
            {
                var value = User.FindFirst("ProfileId")?.Value;
                if (!int.TryParse(value, out var id))
                {
                    throw new UnauthorizedAccessException("ProfileId claim is missing or invalid.");
                }
                return id;
            }
        }

        public ReservationController(IReservationService reservationService)
        {
            _reservationService = reservationService;
        }

        /// <summary>
        /// Retrieves all reservations with details (Admin only).
        /// </summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>List of reservations.</returns>
        /// <response code="200">Returns the list of reservations.</response>
        /// <response code="401">Unauthorized.</response>
        /// <response code="403">Forbidden.</response>
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<ActionResult<List<ReservationDTO>>> GetReservations(CancellationToken cancellationToken)
        {
            var result = await _reservationService.GetReservationsWithDetailsAsync(cancellationToken).ConfigureAwait(false);

            return Ok(result);
        }

        /// <summary>
        /// Retrieves a reservation by identifier with details (Admin only).
        /// </summary>
        /// <param name="id">Reservation identifier.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Reservation details.</returns>
        /// <response code="200">Returns the reservation details.</response>
        /// <response code="401">Unauthorized.</response>
        /// <response code="403">Forbidden.</response>
        /// <response code="404">Reservation not found.</response>
        [Authorize(Roles = "Admin")]
        [HttpGet("{id}")]
        public async Task<ActionResult<ReservationDTO>> GetReservation(int id, CancellationToken cancellationToken)
        {
            var result = await _reservationService.GetReservationWithDetailsAsync(id, cancellationToken).ConfigureAwait(false);

            return Ok(result);
        }

        /// <summary>
        /// Creates a reservation for the current customer (based on ProfileId claim).
        /// </summary>
        /// <param name="model">Reservation creation data.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Created reservation.</returns>
        /// <response code="201">Reservation successfully created.</response>
        /// <response code="400">Invalid request data.</response>
        /// <response code="401">Unauthorized.</response>
        /// <response code="403">Forbidden.</response>
        [Authorize(Roles = "Customer")]
        [HttpPost]
        public async Task<ActionResult<ReservationDTO>> CreateReservation([FromBody] CreateReservationRequest model,CancellationToken cancellationToken)
        {
            var result = await _reservationService.CreateReservationAsync(CustomerId, model, cancellationToken).ConfigureAwait(false);

            return CreatedAtAction(nameof(GetReservation), new { id = result.Id }, result);
        }

        /// <summary>
        /// Deletes a reservation by identifier (Admin only).
        /// </summary>
        /// <param name="id">Reservation identifier.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <response code="204">Reservation successfully deleted.</response>
        /// <response code="401">Unauthorized.</response>
        /// <response code="403">Forbidden.</response>
        /// <response code="404">Reservation not found.</response>
        [Authorize(Roles = "Admin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteReservation(int id, CancellationToken cancellationToken)
        {
            await _reservationService.DeleteReservationAsync(id, cancellationToken).ConfigureAwait(false);

            return NoContent();
        }

        /// <summary>
        /// Retrieves a reservations for a current customer with details (Customer only).
        /// </summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Reservation details.</returns>
        /// <response code="200">Returns the reservation details.</response>
        /// <response code="401">Unauthorized.</response>
        /// <response code="403">Forbidden.</response>
        /// <response code="404">Reservation not found.</response>
        [HttpGet("customers/current/reservations")]
        [Authorize(Roles = "Customer")]
        public async Task<ActionResult<PaginatedResult<ReservationDTO>>> GetCurrentCustomerReservations( CancellationToken cancellationToken,int page = 1,int pageSize = 10)
        {
            var result = await _reservationService.GetReservationsByCustomerPaginatedAsync(CustomerId,cancellationToken,page,pageSize).ConfigureAwait(false);

            return Ok(result);
        }
    }
}
