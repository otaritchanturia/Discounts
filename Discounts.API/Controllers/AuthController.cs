using Asp.Versioning;
using Discounts.Application.Models.Auth;
using Discounts.Application.Services.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Discounts.API.Controllers
{
    /// <summary>
    /// Allows login
    /// </summary>
    [AllowAnonymous]
    [Route("api/[controller]")]
    [ApiController]
    [ApiVersion("1.0")]
    [ApiVersion("2.0")]
    [Produces("application/json")]
    public class AuthController : ControllerBase
    {
        private readonly IUserService _userService;

        public AuthController(IUserService userService)
        {
            _userService = userService;
        }

        /// <summary>
        /// Authenticates a user and returns a JWT token.
        /// </summary>
        /// <param name="model">User login credentials.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>JWT access token.</returns>
        /// <response code="200">Login successful. Returns JWT token.</response>
        /// <response code="400">Invalid login request.</response>
        /// <response code="401">Invalid email or password.</response>
        [HttpPost("Login")]
        public async Task<ActionResult<string>> Login(UserLoginRequestModel model,CancellationToken cancellationToken)
        {
            var result = await _userService.LoginAsync(model, cancellationToken).ConfigureAwait(false);

            return Ok(result);
        }


    }
}
