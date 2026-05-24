using Asp.Versioning;
using Discounts.API.Models.Examples;
using Discounts.Application.Models.Auth.Register;
using Discounts.Application.Models.Merchant;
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
    /// Manages merchant operations such as registration and admin management.
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    [ApiVersion("2.0")]
    [Produces("application/json")]
    public class MerchantController : ControllerBase
    {
        private readonly IMerchantService _merchantService;

        public MerchantController(IMerchantService merchantService)
        {
            _merchantService = merchantService;
        }

        /// <summary>
        /// Retrieves merchants in a paginated format.
        /// </summary>
        /// <param name="queryParameters">Pagination parameters.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Paginated list of merchants.</returns>
        /// <response code="200">Returns paginated list of merchants.</response>
        /// <response code="400">Invalid pagination parameters.</response>
        /// <response code="401">Unauthorized.</response>
        /// <response code="403">Forbidden.</response>
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<ActionResult<PaginatedResult<MerchantDTO>>> GetMerchants([FromQuery] QueryParameters queryParameters,CancellationToken cancellationToken)
        {
            var result = await _merchantService.GetMerchantsPaginatedAsync(queryParameters, cancellationToken).ConfigureAwait(false);

            return Ok(result);
        }

        /// <summary>
        /// Retrieves a merchant by identifier.
        /// </summary>
        /// <param name="id">Merchant identifier.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Merchant details.</returns>
        /// <response code="200">Returns merchant details.</response>
        /// <response code="401">Unauthorized.</response>
        /// <response code="403">Forbidden.</response>
        /// <response code="404">Merchant not found.</response>
        [Authorize(Roles = "Admin")]
        [HttpGet("{id}")]
        public async Task<ActionResult<MerchantDTO>> GetMerchant(int id,CancellationToken cancellationToken)
        {
            var result = await _merchantService.GetMerchantAsync(id, cancellationToken).ConfigureAwait(false);

            return Ok(result);
        }

        /// <summary>
        /// Deletes a merchant by identifier.
        /// </summary>
        /// <param name="id">Merchant identifier.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <response code="204">Merchant successfully deleted.</response>
        /// <response code="401">Unauthorized.</response>
        /// <response code="403">Forbidden.</response>
        /// <response code="404">Merchant not found.</response>
        [Authorize(Roles = "Admin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteMerchant(int id,CancellationToken cancellationToken)
        {
            await _merchantService.DeleteMerchantAsync(id, cancellationToken).ConfigureAwait(false);

            return NoContent();
        }

        /// <summary>
        /// Registers a new merchant.
        /// </summary>
        /// <param name="model">Merchant registration data.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <response code="201">Merchant successfully registered.</response>
        /// <response code="400">Invalid registration data.</response>
        [AllowAnonymous]
        [HttpPost]
        [SwaggerRequestExample(typeof(MerchantRegisterModel), typeof(CreateMerchantExample))]

        public async Task<IActionResult> RegisterMerchant([FromBody] MerchantRegisterModel model,CancellationToken cancellationToken)
        {
            await _merchantService.RegisterMerchantAsync(model, cancellationToken).ConfigureAwait(false);

            return Created();
        }

        /// <summary>
        /// Updates an existing merchant.
        /// </summary>
        /// <param name="id">Merchant identifier.</param>
        /// <param name="model">Updated merchant data.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <response code="204">Merchant successfully updated.</response>
        /// <response code="400">Invalid merchant data.</response>
        /// <response code="401">Unauthorized.</response>
        /// <response code="403">Forbidden.</response>
        /// <response code="404">Merchant not found.</response>
        /// <response code="409">Conflict while updating merchant.</response>
        [Authorize(Roles = "Admin")]
        [HttpPut("{id}")]
        [SwaggerRequestExample(typeof(UpdateMerchantRequest), typeof(UpdateMerchantExample))]

        public async Task<IActionResult> UpdateMerchant(int id,[FromBody] UpdateMerchantRequest model,CancellationToken cancellationToken)
        {
            await _merchantService
                .UpdateMerchantAsync(id, model, cancellationToken)
                .ConfigureAwait(false);

            return NoContent();
        }

        /// <summary>
        /// Change Merchant account status, Inactive,Blocked,Active
        /// </summary>
        /// <param name="id">merchant id</param>
        /// <param name="status">Active,Inactive,Blocked</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Nothing</returns>
        /// <response code="204">Merchant successfully patched.</response>
        /// <response code="400">Invalid merchant data.</response>
        /// <response code="401">Unauthorized.</response>
        /// <response code="403">Forbidden.</response>
        /// <response code="404">Merchant not found.</response>
        [HttpPatch("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ChangeMerchantStatus(int id,AccountStatus status,CancellationToken cancellationToken)
        {
            await _merchantService.ChangeAccountStatusCustomerAsync(id, status,cancellationToken).ConfigureAwait(false);

            return NoContent();
        }
    }
}
