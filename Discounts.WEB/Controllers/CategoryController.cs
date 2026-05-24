using Discounts.Application.Models.Category;
using Discounts.Application.Models.Pagination;
using Discounts.Application.Services.Abstractions;
using Discounts.Application.Validators;
using Microsoft.AspNetCore.Mvc;

namespace Discounts.WEB.Controllers
{
    public class CategoryController : Controller
    {
        private readonly ICategoryService _categoryService;

        public CategoryController(ICategoryService categoryService)
        {
            _categoryService = categoryService;
        }

        public IActionResult Index()
        {
            return View();
        }

        public async Task<IActionResult> Categories(QueryParameters queryParameters, CancellationToken cancellationToken)
        {
            if (queryParameters.Search != null)
            {
                ViewData["Search"] = queryParameters.Search;
            }

            var categories = await _categoryService.GetCategoriesWithSearchPaginatedAsync(queryParameters, cancellationToken).ConfigureAwait(false);
            return View(categories);
        }

        [HttpPost]
        public async Task<IActionResult> AddCategory(CreateCategoryRequestModel model, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Bad category name";
                return RedirectToAction(nameof(Categories));
            }

            try
            {
                await _categoryService.CreateCategoryAsync(model, cancellationToken).ConfigureAwait(false);
                TempData["Success"] = "Category created successfully!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Categories));
        }

        [HttpGet]
        public IActionResult EditCategory()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> EditCategory(int id, UpdateCategoryRequestModel model, CancellationToken cancellationToken)
        {
            var validator = new UpdateCategoryRequestModelValidator();

            var result = await validator.ValidateAsync(model, cancellationToken).ConfigureAwait(false);

            if (!result.IsValid)
            {
                TempData["Error"] = string.Join("; ", result.Errors.Select(e => e.ErrorMessage));
                return RedirectToAction(nameof(Categories));
            }

            try
            {
                await _categoryService.UpdateCategoryAsync(id, model, cancellationToken).ConfigureAwait(false);
                TempData["Success"] = "Category updated successfully!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Categories));
        }

        [HttpGet]
        public async Task<IActionResult> DeleteCategory(int id, CancellationToken cancellationToken)
        {
            try
            {
                await _categoryService.DeleteCategoryAsync(id, cancellationToken).ConfigureAwait(false);
                return RedirectToAction(nameof(Categories));
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Categories));
            }
        }
    }
}
