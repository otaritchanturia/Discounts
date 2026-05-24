using Asp.Versioning;
using Discounts.API.Models.Examples;
using Discounts.Application.Models.Auth.Register;
using Discounts.Application.Models.Customer;
using Discounts.Application.Models.Merchant;
using Discounts.Application.Models.Offer;
using Discounts.Application.Models.Pagination;
using Discounts.Application.Services.Abstractions;
using Discounts.Application.Services.Implementations;
using Discounts.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Filters;

namespace Discounts.API.Controllers
{
    /// <summary>
    /// Manages customer operations such as registration and admin management.
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    [ApiVersion("1.0")]
    [ApiVersion("2.0")]
    [Produces("application/json")]
    public class CustomerController : ControllerBase
    {
        private readonly ICustomerService _customerService;

        public CustomerController(ICustomerService customerService)
        {
            _customerService = customerService;
        }

        /// <summary>
        /// Retrieves customers in a paginated format.
        /// </summary>
        /// <param name="queryParameters">Pagination parameters (page, pageSize).</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Paginated list of customers.</returns>
        /// <response code="200">Returns paginated list of customers.</response>
        /// <response code="400">Invalid pagination parameters.</response>
        /// <response code="401">Unauthorized.</response>
        /// <response code="403">Forbidden.</response>
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<ActionResult<PaginatedResult<CustomerDTO>>> GetCustomers([FromQuery] QueryParameters queryParameters,CancellationToken cancellationToken)
        {
            var result = await _customerService.GetCustomersPaginatedAsync(queryParameters, cancellationToken).ConfigureAwait(false);

            return Ok(result);
        }

        /// <summary>
        /// Retrieves a customer by identifier.
        /// </summary>
        /// <param name="id">Customer identifier.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Customer details.</returns>
        /// <response code="200">Returns customer details.</response>
        /// <response code="401">Unauthorized.</response>
        /// <response code="403">Forbidden.</response>
        /// <response code="404">Customer not found.</response>
        [Authorize(Roles = "Admin")]
        [HttpGet("{id}")]
        public async Task<ActionResult<CustomerDTO>> GetCustomer(int id,CancellationToken cancellationToken)
        {
            var result = await _customerService.GetCustomerAsync(id, cancellationToken).ConfigureAwait(false);

            return Ok(result);
        }

        /// <summary>
        /// Registers a new customer.
        /// </summary>
        /// <param name="model">Customer registration data.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <response code="201">Customer successfully registered.</response>
        /// <response code="400">Invalid registration data.</response>
        [AllowAnonymous]
        [HttpPost]
        [SwaggerRequestExample(typeof(CustomerRegisterModel), typeof(CreateCustomerExample))]
        public async Task<IActionResult> RegisterCustomer([FromBody] CustomerRegisterModel model,CancellationToken cancellationToken)
        {
            await _customerService.RegisterCustomerAsync(model, cancellationToken).ConfigureAwait(false);

            return Created();
        }

        /// <summary>
        /// Deletes a customer by identifier.
        /// </summary>
        /// <param name="id">Customer identifier.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <response code="204">Customer successfully deleted.</response>
        /// <response code="401">Unauthorized.</response>
        /// <response code="403">Forbidden.</response>
        /// <response code="404">Customer not found.</response>
        [Authorize(Roles = "Admin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteCustomer(int id,CancellationToken cancellationToken)
        {
            await _customerService.DeleteCustomerAsync(id, cancellationToken).ConfigureAwait(false);

            return NoContent();
        }

        /// <summary>
        /// Updates an existing customer.
        /// </summary>
        /// <param name="id">Customer identifier.</param>
        /// <param name="model">Updated customer data.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <response code="204">Customer successfully updated.</response>
        /// <response code="400">Invalid customer data.</response>
        /// <response code="401">Unauthorized.</response>
        /// <response code="403">Forbidden.</response>
        /// <response code="404">Customer not found.</response>
        /// <response code="409">Conflict while updating customer.</response>
        [Authorize(Roles = "Admin")]
        [HttpPut("{id}")]
        [SwaggerRequestExample(typeof(UpdateCustomerRequest), typeof(UpdateCustomerExample))]
        public async Task<IActionResult> UpdateCustomer(int id,[FromBody] UpdateCustomerRequest model,CancellationToken cancellationToken)
        {
            await _customerService.UpdateCustomerAsync(id, model, cancellationToken).ConfigureAwait(false);

            return NoContent();
        }

        /// <summary>
        /// Change Customer account status, Inactive,Blocked,Active
        /// </summary>
        /// <param name="id">customer id</param>
        /// <param name="status">Active,Inactive,Blocked</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Nothing</returns>
        /// <response code="204">Customer successfully patched.</response>
        /// <response code="400">Invalid customer data.</response>
        /// <response code="401">Unauthorized.</response>
        /// <response code="403">Forbidden.</response>
        /// <response code="404">Customer not found.</response>
        [HttpPatch("{id}")]
        [Authorize(Roles ="Admin")]
        public async Task<IActionResult> ChangeMerchantStatus(int id, AccountStatus status, CancellationToken cancellationToken)
        {
            await _customerService.ChangeAccountStatusCustomerAsync(id, status, cancellationToken).ConfigureAwait(false);

            return NoContent();
        }
    }
}
