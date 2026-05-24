using Asp.Versioning;
using Discounts.Application.Models.Category;
using Discounts.Application.Services.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Discounts.API.Controllers
{
    /// <summary>
    /// Manages category operations. Accessible only by Admin users.
    /// </summary>
    [Authorize(Roles = "Admin")]
    [Route("api/[controller]")]
    [ApiController]
    [ApiVersion("2.0")]
    [Produces("application/json")]
    public class CategoryController : ControllerBase
    {
        private readonly ICategoryService _categoryService;

        public CategoryController(ICategoryService categoryService)
        {
            _categoryService = categoryService;
        }

        /// <summary>
        /// Retrieves all categories.
        /// </summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>List of categories.</returns>
        /// <response code="200">Returns list of categories.</response>
        /// <response code="401">Unauthorized.</response>
        /// <response code="403">Forbidden.</response>
        [HttpGet]
        public async Task<ActionResult<List<CategoryDTO>>> GetCategories(CancellationToken cancellationToken)
        {
            var result = await _categoryService.GetCategoriesAsync(cancellationToken).ConfigureAwait(false);

            return Ok(result);
        }

        /// <summary>
        /// Retrieves a category by its identifier.
        /// </summary>
        /// <param name="id">Category identifier.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Category details.</returns>
        /// <response code="200">Returns category details.</response>
        /// <response code="401">Unauthorized.</response>
        /// <response code="403">Forbidden.</response>
        /// <response code="404">Category not found.</response>
        [HttpGet("{id}")]
        public async Task<ActionResult<CategoryDTO>> GetCategory(int id, CancellationToken cancellationToken)
        {
            var result = await _categoryService.GetCategoryAsync(id, cancellationToken).ConfigureAwait(false);

            return Ok(result);
        }

        /// <summary>
        /// Creates a new category and returns created category dto.
        /// </summary>
        /// <param name="model">Category creation data.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Created category.</returns>
        /// <response code="201">Category successfully created.</response>
        /// <response code="400">Invalid category data.</response>
        /// <response code="401">Unauthorized.</response>
        /// <response code="403">Forbidden.</response>
        /// <response code="409">Category already exists or conflict occurred.</response>
        [HttpPost]
        public async Task<ActionResult<CategoryDTO>> CreateCategory([FromBody] CreateCategoryRequestModel model,CancellationToken cancellationToken)
        {
            var result = await _categoryService.CreateCategoryAsync(model, cancellationToken).ConfigureAwait(false);

            return CreatedAtAction(nameof(GetCategory), new { id = result.Id, version = "2.0" }, result);
        }

        /// <summary>
        /// Deletes a category by its identifier.
        /// </summary>
        /// <param name="id">Category identifier.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <response code="204">Category successfully deleted.</response>
        /// <response code="401">Unauthorized.</response>
        /// <response code="403">Forbidden.</response>
        /// <response code="404">Category not found.</response>
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteCategory(int id, CancellationToken cancellationToken)
        {
            await _categoryService.DeleteCategoryAsync(id, cancellationToken).ConfigureAwait(false);

            return NoContent();
        }

        /// <summary>
        /// Updates an existing category.
        /// </summary>
        /// <param name="id">Category identifier.</param>
        /// <param name="model">Updated category data.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Updated category.</returns>
        /// <response code="200">Category successfully updated.</response>
        /// <response code="400">Invalid category data.</response>
        /// <response code="401">Unauthorized.</response>
        /// <response code="403">Forbidden.</response>
        /// <response code="404">Category not found.</response>
        /// <response code="409">Conflict while updating category.</response>
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateCategory(int id,[FromBody] UpdateCategoryRequestModel model,CancellationToken cancellationToken)
        {
            var result = await _categoryService.UpdateCategoryAsync(id, model, cancellationToken).ConfigureAwait(false);

            return Ok(result);
        }
    }
}
