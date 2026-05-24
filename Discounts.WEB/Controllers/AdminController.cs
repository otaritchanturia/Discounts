using Discounts.Application.Models.Auth.Register;
using Discounts.Application.Models.Category;
using Discounts.Application.Models.Customer;
using Discounts.Application.Models.Merchant;
using Discounts.Application.Models.Pagination;
using Discounts.Application.Services.Abstractions;
using Discounts.Application.Validators;
using Discounts.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Discounts.WEB.Controllers
{
    [Authorize(Roles ="Admin")]
    public class AdminController : Controller
    {
        private readonly ICustomerService _customerService;
        private readonly IMerchantService _merchantService;
        private readonly IOfferService _offerService;
        private readonly ICategoryService _categoryService;

        public AdminController(ICustomerService customerService,IMerchantService merchantService,IOfferService offerService,ICategoryService categorySerice)
        {
            _customerService = customerService;
            _merchantService = merchantService;
            _offerService = offerService;
            _categoryService = categorySerice;
        }

        public IActionResult Index()
        {
            return View();
        }

        public async Task<IActionResult> Dashboard(CancellationToken cancellationToken)
        {
            var viewModel = new AdminDashboardViewModel();

            viewModel.TotalMerchants = await _merchantService.CountMerchants(cancellationToken).ConfigureAwait(false);
            viewModel.TotalCustomers = await _customerService.CountCustomers(cancellationToken).ConfigureAwait(false);
            viewModel.PendingOffersCount = await _offerService.CountOffers(cancellationToken).ConfigureAwait(false);
            viewModel.TotalCategories = await _categoryService.CountCategories(cancellationToken).ConfigureAwait(false);

            var recentOffers = await _offerService.GetPendingOffersPaginatedAsync(new QueryParameters {Page = 1,PageSize = 3 }, cancellationToken).ConfigureAwait(false);
            var latestMerchants = await _merchantService.GetMerchantsPaginatedAsync(new QueryParameters { Page = 1, PageSize = 3 }, cancellationToken).ConfigureAwait(false);

            viewModel.RecentOffers = recentOffers.Items;
            viewModel.LatestMerchants = latestMerchants.Items;

            return View(viewModel);
        }

        public async Task<IActionResult> Customers(QueryParameters queryParameters,CancellationToken cancellationToken)
        {
            var paginatedResult = await _customerService.GetCustomersPaginatedAsync(queryParameters, cancellationToken).ConfigureAwait(false);
            if(queryParameters.Search != null)
            {
                ViewData["Search"] = queryParameters.Search;
            }
            return View(paginatedResult);
        }

        public async Task<IActionResult> Merchants(QueryParameters queryParameters,CancellationToken cancellationToken)
        {
            var paginatedResult = await _merchantService.GetMerchantsPaginatedAsync(queryParameters, cancellationToken).ConfigureAwait(false);
            if (queryParameters.Search != null)
            {
                ViewData["Search"] = queryParameters.Search;
            }
            return View(paginatedResult);
        }

        [HttpPost]
        public async Task<IActionResult> ChangeCustomerStatus(int id,AccountStatus status, CancellationToken cancellationToken)
        {
            await _customerService.ChangeAccountStatusCustomerAsync(id,status, cancellationToken).ConfigureAwait(false);
            TempData["Success"] = "Customer status update successfully";

            return RedirectToAction(nameof(Customers));
        }

        [HttpPost]
        public async Task<IActionResult> ChangeMerchantStatus(int id,AccountStatus status,CancellationToken cancellationToken)
        {
            await _merchantService.ChangeAccountStatusCustomerAsync(id, status, cancellationToken).ConfigureAwait(false);
            return RedirectToAction(nameof(Merchants));
        }

        [HttpPost]
        public async Task<IActionResult> RegisterCustomer(CustomerRegisterModel model, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Validation failed";
                return RedirectToAction(nameof(Customers));
            }

            try
            {
                await _customerService.RegisterCustomerAsync(model, cancellationToken).ConfigureAwait(false);
                TempData["Success"] = "Customer created successfully!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Customers));
        }

        [HttpPost]
        public async Task<IActionResult> RegisterMerchant(MerchantRegisterModel model, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Validation failed";
                return RedirectToAction(nameof(Customers));
            }

            try
            {
                await _merchantService.RegisterMerchantAsync(model, cancellationToken).ConfigureAwait(false);
                TempData["Success"] = "Customer created successfully!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Merchants));
        }

        [HttpGet]
        public IActionResult EditCustomer(int id, CancellationToken cancellationToken)
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> EditCustomer(int id,UpdateCustomerRequest model, CancellationToken cancellationToken)
        {
            var validator = new UpdateCustomerRequestValidator();

            var result = await validator.ValidateAsync(model, cancellationToken).ConfigureAwait(false);

            if (!result.IsValid)
            {
                TempData["Error"] = string.Join("; ", result.Errors.Select(e => e.ErrorMessage));
                return RedirectToAction(nameof(Customers));
            }

            try
            {
                await _customerService.UpdateCustomerAsync(id, model, cancellationToken).ConfigureAwait(false);
                TempData["Success"] = "Customer updated successfully!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Customers));
        }

        [HttpGet]
        public IActionResult EditMerchant(int id, CancellationToken cancellationToken)
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> EditMerchant(int id, UpdateMerchantRequest model, CancellationToken cancellationToken)
        {
            var validator = new UpdateMerchantRequestValidator();

            var result = await validator.ValidateAsync(model, cancellationToken).ConfigureAwait(false);

            if (!result.IsValid)
            {
                TempData["Error"] = string.Join("; ", result.Errors.Select(e => e.ErrorMessage));
                return RedirectToAction(nameof(Merchants));
            }

            try
            {
                await _merchantService.UpdateMerchantAsync(id, model, cancellationToken).ConfigureAwait(false);
                TempData["Success"] = "Merchant updated successfully!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Merchants));
        }

        public async Task<IActionResult> Offers(QueryParameters queryParameters, CancellationToken cancellationToken)
        {
            if (queryParameters.Search != null)
            {
                ViewData["Search"] = queryParameters.Search;
            }

            var offers = await _offerService.GetPendingOffersPaginatedAsync(queryParameters, cancellationToken).ConfigureAwait(false);
            return View(offers);
        }
    }
}
