using Asp.Versioning;
using Discounts.Application.Models.GlobalSettings;
using Discounts.Application.Services.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Discounts.API.Controllers
{
    /// <summary>
    /// Manages application-wide global settings. Accessible only by Admin users.
    /// </summary>
    [Authorize(Roles = "Admin")]
    [Route("api/[controller]")]
    [ApiController]
    [ApiVersion("2.0")]
    [Produces("application/json")]
    public class GlobalSettingsController : ControllerBase
    {
        private readonly IGlobalSettingsService _globalSettingsService;

        public GlobalSettingsController(IGlobalSettingsService globalSettingsService)
        {
            _globalSettingsService = globalSettingsService;
        }

        /// <summary>
        /// Retrieves all global settings.
        /// </summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>List of global settings.</returns>
        /// <response code="200">Returns list of global settings.</response>
        /// <response code="401">Unauthorized.</response>
        /// <response code="403">Forbidden.</response>
        [HttpGet]
        public async Task<ActionResult<List<GlobalSettingsDto>>> GetAllGlobalSettings(CancellationToken cancellationToken)
        {
            var result = await _globalSettingsService.GetAllAsync(cancellationToken).ConfigureAwait(false);

            return Ok(result);
        }

        /// <summary>
        /// Retrieves a global setting by identifier.
        /// </summary>
        /// <param name="id">Global setting identifier.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Global setting details.</returns>
        /// <response code="200">Returns global setting details.</response>
        /// <response code="401">Unauthorized.</response>
        /// <response code="403">Forbidden.</response>
        /// <response code="404">Global setting not found.</response>
        [HttpGet("{id}")]
        public async Task<ActionResult<GlobalSettingsDto>> GetGlobalSettings(int id,CancellationToken cancellationToken)
        {
            var result = await _globalSettingsService.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);

            return Ok(result);
        }

        /// <summary>
        /// Updates a global setting value.
        /// </summary>
        /// <param name="id">Global setting identifier.</param>
        /// <param name="request">Update request containing the new value.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Updated global setting.</returns>
        /// <response code="200">Global setting successfully updated.</response>
        /// <response code="400">Invalid update request.</response>
        /// <response code="401">Unauthorized.</response>
        /// <response code="403">Forbidden.</response>
        /// <response code="404">Global setting not found.</response>
        [HttpPatch("{id}")]
        public async Task<ActionResult<GlobalSettingsDto>> UpdateGlobalSettings(int id,[FromBody] UpdateGlobalSettingsRequest request,CancellationToken cancellationToken)
        {
            var result = await _globalSettingsService.UpdateAsync(id, request.Value, cancellationToken).ConfigureAwait(false);

            return Ok(result);
        }
    }
}
