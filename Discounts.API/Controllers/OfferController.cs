using Asp.Versioning;
using Discounts.API.Models.Examples;
using Discounts.Application.Models.Offer;
using Discounts.Application.Models.Pagination;
using Discounts.Application.Services.Abstractions;
using Discounts.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Filters;

namespace Discounts.API.Controllers
{
    /// <summary>
    /// Manages offer operations, including admin browsing and merchant offer management.
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    [ApiVersion("2.0")]
    [Produces("application/json")]
    public class OfferController : ControllerBase
    {
        private readonly IOfferService _offerService;

        private int MerchantId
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

        public OfferController(IOfferService offerService)
        {
            _offerService = offerService;
        }

        /// <summary>
        /// Retrieves all offers (with details) in a paginated format(Admin only).
        /// </summary>
        /// <param name="queryParameters">Pagination parameters.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Paginated list of offers.</returns>
        /// <response code="200">Returns paginated list of offers.</response>
        /// <response code="400">Invalid pagination parameters.</response>
        /// <response code="401">Unauthorized.</response>
        /// <response code="403">Forbidden.</response>
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<ActionResult<PaginatedResult<OfferDTO>>> GetOffers([FromQuery] QueryParameters queryParameters,CancellationToken cancellationToken)
        {
            var result = await _offerService.GetAllOfferWithDetailsAsync(queryParameters, cancellationToken).ConfigureAwait(false);

            return Ok(result);
        }

        /// <summary>
        /// Retrieves an offer by identifier (with details)(Admin only).
        /// </summary>
        /// <param name="id">Offer identifier.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Offer details.</returns>
        /// <response code="200">Returns offer details.</response>
        /// <response code="401">Unauthorized.</response>
        /// <response code="403">Forbidden.</response>
        /// <response code="404">Offer not found.</response>
        [Authorize(Roles = "Admin")]
        [HttpGet("{id}")]
        public async Task<ActionResult<OfferDTO>> GetOffer(int id,CancellationToken cancellationToken)
        {
            var result = await _offerService.GetOfferWithDetailsAsync(id, cancellationToken).ConfigureAwait(false);

            return Ok(result);
        }

        /// <summary>
        /// Retrieves offers for a currently authenticated merchant (with details) in a paginated format(Merchant only).
        /// </summary>
        /// <param name="queryParameters">Pagination parameters.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Paginated list of merchant offers.</returns>
        /// <response code="200">Returns paginated list of merchant offers.</response>
        /// <response code="400">Invalid pagination parameters.</response>
        /// <response code="401">Unauthorized.</response>
        /// <response code="403">Forbidden.</response>
        [Authorize(Roles ="Merchant")]
        [HttpGet("merchants/current/offers")]
        public async Task<ActionResult<PaginatedResult<OfferDTO>>> GetCurrentMerchantOffers( [FromQuery] QueryParameters queryParameters,CancellationToken cancellationToken)
        {
            var result = await _offerService.GetOffersByMerchantIdWithSearchSortingWithDetailsPaginatedAsync(MerchantId, queryParameters, cancellationToken).ConfigureAwait(false);

            return Ok(result);
        }

        /// <summary>
        /// Retrieves offers for a specific merchant (with details) in a paginated format(Admin only).
        /// </summary>
        /// <param name="id">Merchant identifier.</param>
        /// <param name="queryParameters">Pagination parameters.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Paginated list of merchant offers.</returns>
        /// <response code="200">Returns paginated list of merchant offers.</response>
        /// <response code="400">Invalid pagination parameters.</response>
        /// <response code="401">Unauthorized.</response>
        /// <response code="403">Forbidden.</response>
        /// <response code="404">Merchant not found.</response>
        [Authorize(Roles = "Admin")]
        [HttpGet("merchants/{id}/offers")]
        public async Task<ActionResult<PaginatedResult<OfferDTO>>> GetOfferByMerchantId(int id,[FromQuery] QueryParameters queryParameters,CancellationToken cancellationToken)
        {
            var result = await _offerService.GetOffersByMerchantIdWithSearchSortingWithDetailsPaginatedAsync(id, queryParameters, cancellationToken).ConfigureAwait(false);

            return Ok(result);
        }

        /// <summary>
        /// Deletes an offer by identifier(Admin only).
        /// </summary>
        /// <param name="id">Offer identifier.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <response code="204">Offer successfully deleted.</response>
        /// <response code="401">Unauthorized.</response>
        /// <response code="403">Forbidden.</response>
        /// <response code="404">Offer not found.</response>
        [Authorize(Roles = "Admin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteOffer(int id,CancellationToken cancellationToken)
        {
            await _offerService.DeleteOfferAsync(id, cancellationToken).ConfigureAwait(false);

            return NoContent();
        }

        /// <summary>
        /// Creates a new offer for the current merchant (Merchant only).
        /// </summary>
        /// <param name="model">Offer creation data.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Created offer.</returns>
        /// <response code="201">Offer successfully created.</response>
        /// <response code="400">Invalid offer data.</response>
        /// <response code="401">Unauthorized.</response>
        /// <response code="403">Forbidden.</response>
        [Authorize(Roles = "Admin,Merchant")]
        [HttpPost]
        [SwaggerRequestExample(typeof(CreateOfferRequest), typeof(CreateOfferExample))]
        public async Task<ActionResult<OfferDTO>> CreateOffer([FromBody] CreateOfferRequest model,CancellationToken cancellationToken)
        {
            var result = await _offerService.CreateOfferAsync(MerchantId, model, cancellationToken).ConfigureAwait(false);

            return CreatedAtAction(nameof(GetOffer), new { id = result.Id }, result);
        }

        /// <summary>
        /// Updates an existing offer for the current merchant (Admin,Merchant Only).
        /// </summary>
        /// <param name="id">Offer identifier.</param>
        /// <param name="model">Updated offer data.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Updated offer.</returns>
        /// <response code="200">Offer successfully updated.</response>
        /// <response code="400">Invalid offer data.</response>
        /// <response code="401">Unauthorized.</response>
        /// <response code="403">Forbidden.</response>
        /// <response code="404">Offer not found.</response>
        /// <response code="409">Conflict while updating offer.</response>
        [Authorize(Roles = "Admin,Merchant")]
        [HttpPut("{id}")]
        public async Task<ActionResult<OfferDTO>> UpdateOffer(int id,[FromBody] UpdateOfferRequest model,CancellationToken cancellationToken)
        {
            var result = await _offerService.UpdateOfferAsync(id, MerchantId, model, cancellationToken).ConfigureAwait(false);

            return Ok(result);
        }

        /// <summary>
        /// Returns all approved offers with pagination support (Authorization required)
        /// </summary>
        /// <param name="queryParameters">query parameters</param>
        /// <param name="categoryIds">category filter</param>
        /// <param name="minPrice">min price defautl 0</param>
        /// <param name="maxPrice">max price default(10000)</param>
        /// <param name="ascending">sort by price ascending or descending</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Approved offers</returns>
        /// <response code="200">Returns paginated list of offers.</response>
        /// <response code="400">Invalid pagination parameters.</response>
        /// <response code="401">Unauthorized.</response>
        /// <response code="403">Forbidden.</response>
        [Authorize(Roles ="Admin,Merchant,Customer")]
        [HttpGet("shop/browse")]
        public async Task<ActionResult<PaginatedResult<OfferDTO>>> GetApprovedOffers([FromQuery] QueryParameters queryParameters,[FromQuery] List<int> categoryIds,int? minPrice,int? maxPrice,bool? ascending,CancellationToken cancellationToken)
        {
            var result = await _offerService.GetOffersWithStatusWithSearchPaginatedAsync(queryParameters, categoryIds, minPrice,maxPrice,OfferStatus.Approved,ascending,cancellationToken).ConfigureAwait(false);

            return Ok(result);
        }
    }
}
