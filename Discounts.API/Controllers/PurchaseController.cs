using Asp.Versioning;
using Discounts.Application.Models.Pagination;
using Discounts.Application.Models.Purchase;
using Discounts.Application.Services.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Discounts.API.Controllers
{
    /// <summary>
    /// Manages purchase operations, including creating purchases and browsing purchase history.
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    [ApiVersion("2.0")]
    [Produces("application/json")]
    public class PurchaseController : ControllerBase
    {
        private readonly IPurchaseService _purchaseService;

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

        public PurchaseController(IPurchaseService purchaseService)
        {
            _purchaseService = purchaseService;
        }

        /// <summary>
        /// Retrieves all purchases in a paginated format (Admin only).
        /// </summary>
        /// <param name="page">Page number (starts from 1).</param>
        /// <param name="pageSize">Page size.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Paginated list of purchases.</returns>
        /// <response code="200">Returns paginated list of purchases.</response>
        /// <response code="400">Invalid pagination parameters.</response>
        /// <response code="401">Unauthorized.</response>
        /// <response code="403">Forbidden.</response>
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<ActionResult<PaginatedResult<PurchaseDTO>>> GetAllPurchases(CancellationToken cancellationToken, int page = 1, int pageSize = 10)
        {
            var result = await _purchaseService.GetPurchasesAsync(cancellationToken, page, pageSize).ConfigureAwait(false);

            return Ok(result);
        }

        /// <summary>
        /// Retrieves a purchase by identifier (Admin only).
        /// </summary>
        /// <param name="id">Purchase identifier.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Purchase details.</returns>
        /// <response code="200">Returns purchase details.</response>
        /// <response code="401">Unauthorized.</response>
        /// <response code="403">Forbidden.</response>
        /// <response code="404">Purchase not found.</response>
        [Authorize(Roles = "Admin")]
        [HttpGet("{id}")]
        public async Task<ActionResult<PurchaseDTO>> GetPurchase(int id, CancellationToken cancellationToken)
        {
            var result = await _purchaseService.GetPurchaseWithDetailsAsync(id, cancellationToken).ConfigureAwait(false);

            return Ok(result);
        }

        /// <summary>
        /// Retrieves purchases for a specific customer in a paginated format(Admin only).
        /// </summary>
        /// <param name="id">Customer identifier.</param>
        /// <param name="queryParameters">Pagination parameters.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Paginated list of customer purchases.</returns>
        /// <response code="200">Returns paginated list of customer purchases.</response>
        /// <response code="400">Invalid pagination parameters.</response>
        /// <response code="401">Unauthorized.</response>
        /// <response code="403">Forbidden.</response>
        /// <response code="404">Customer not found.</response>
        [HttpGet("customers/{id}/purchases")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<PaginatedResult<PurchaseDTO>>> GetPurchaseByCustomer(int id, [FromQuery] QueryParameters queryParameters, CancellationToken cancellationToken)
        {
            var result = await _purchaseService.GetPurchasesByCustomerAsync(id, queryParameters, cancellationToken).ConfigureAwait(false);

            return Ok(result);
        }

        /// <summary>
        /// Retrieves purchases for a specific merchant in a paginated format(Admin only).
        /// </summary>
        /// <param name="id">Merchant identifier.</param>
        /// <param name="queryParameters">Pagination parameters.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Paginated list of merchant purchases.</returns>
        /// <response code="200">Returns paginated list of merchant purchases.</response>
        /// <response code="400">Invalid pagination parameters.</response>
        /// <response code="401">Unauthorized.</response>
        /// <response code="403">Forbidden.</response>
        /// <response code="404">Merchant not found.</response>
        [HttpGet("merchants/{id}/purchases")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<PaginatedResult<PurchaseDTO>>> GetPurchaseByMerchant(int id, [FromQuery] QueryParameters queryParameters, CancellationToken cancellationToken)
        {
            var result = await _purchaseService.GetPurchasesByMerchantWithDetailsAsync(id, queryParameters, cancellationToken).ConfigureAwait(false);

            return Ok(result);
        }

        /// <summary>
        /// Creates a purchase for the current customer (Customer Only).
        /// </summary>
        /// <param name="model">Purchase creation data.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Created purchase.</returns>
        /// <response code="201">Purchase successfully created.</response>
        /// <response code="400">Invalid purchase data.</response>
        /// <response code="401">Unauthorized.</response>
        /// <response code="403">Forbidden.</response>
        [Authorize(Roles = "Customer")]
        [HttpPost]
        public async Task<ActionResult<PurchaseDTO>> CreatePurchase([FromBody] CreatePurchaseRequest model, CancellationToken cancellationToken)
        {
            var result = await _purchaseService.CreatePurchaseAsync(model, CustomerId, cancellationToken).ConfigureAwait(true);

            return CreatedAtAction(nameof(GetPurchase), new { id = result.Id }, result);
        }

        /// <summary>
        /// Deletes a purchase by identifier (Admin only).
        /// </summary>
        /// <param name="id">Purchase identifier.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <response code="204">Purchase successfully deleted.</response>
        /// <response code="401">Unauthorized.</response>
        /// <response code="403">Forbidden.</response>
        /// <response code="404">Purchase not found.</response>
        [Authorize(Roles = "Admin")]
        [HttpDelete]
        public async Task<IActionResult> DeletePurchase(int id, CancellationToken cancellationToken)
        {
            await _purchaseService.DeletePurchaseAsync(id, cancellationToken).ConfigureAwait(false);

            return NoContent();
        }

        /// <summary>
        /// Retrieves purchases of a authenticated customer in a paginated format (Customer Only).
        /// </summary>
        /// <param name="queryParameters">Pagination parameters.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Paginated list of customer purchases.</returns>
        /// <response code="200">Returns paginated list of customer purchases, if not found than empty.</response>
        /// <response code="400">Invalid pagination parameters.</response>
        /// <response code="401">Unauthorized.</response>
        /// <response code="403">Forbidden.</response>
        [Authorize(Roles ="Customer")]
        [HttpGet("customers/current")]
        public async Task<IActionResult> GetCurrentCustomerPurchase([FromQuery] QueryParameters queryParameters, CancellationToken cancellationToken)
        {
            var result = await _purchaseService.GetPurchasesByCustomerAsync(CustomerId, queryParameters, cancellationToken).ConfigureAwait(false);

            return Ok(result);
        }
    }
}
