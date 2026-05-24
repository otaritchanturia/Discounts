using Discounts.Application.Models.Auth.Register;
using Discounts.Application.Models.Pagination;
using Discounts.Application.Services.Abstractions;
using Discounts.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Discounts.WEB.Controllers
{
    public class CustomerController : Controller
    {
        private readonly ICustomerService _customerService;
        private readonly IOfferService _offerService;
        private readonly ICategoryService _categoryService;
        private readonly IReservationService _reservationService;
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

        public CustomerController(ICustomerService customerService,IOfferService offerService,ICategoryService categoryService,IReservationService reservationService,IPurchaseService purchaseService)
        {
            _customerService = customerService;
            _offerService = offerService;
            _categoryService = categoryService;
            _reservationService = reservationService;
            _purchaseService = purchaseService;
        }

        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Register()
        {
            return View();
        }
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Reservations(CancellationToken cancellationToken)
        {
            var reservations = await _reservationService.GetReservationsByCustomerPaginatedAsync(CustomerId, cancellationToken).ConfigureAwait(false);

            return View(reservations);
        }

        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> Register(CustomerRegisterModel model, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                await _customerService.RegisterCustomerAsync(model, cancellationToken).ConfigureAwait(false);
                TempData["Success"] = "Customer registered";
                return RedirectToAction("Login","Account");
            }
            catch(Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View(model);
            }
        }

        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Offers(QueryParameters queryParameters, string? categoryIds,int? minPrice,int? maxPrice,bool? ascending, CancellationToken cancellationToken)
        {
            var categoryIdList = (categoryIds ?? "")
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(x => int.TryParse(x, out var id) ? id : (int?)null)
                .Where(x => x.HasValue)
                .Select(x => x!.Value)
                .ToList();

            var result = await _offerService
                .GetOffersWithStatusWithSearchPaginatedAsync(queryParameters, categoryIdList,minPrice,maxPrice, OfferStatus.Approved,ascending, cancellationToken)
                .ConfigureAwait(false);

            ViewBag.Categories = await _categoryService.GetCategoriesAsync(cancellationToken).ConfigureAwait(false);
            return View(result);
        }

        [Authorize(Roles = "Customer")]
        [HttpGet]
        public async Task<IActionResult> Coupons(QueryParameters queryParameters, CancellationToken cancellationToken)
        {
            var result = await _purchaseService.GetPurchasesByCustomerAsync(CustomerId, queryParameters, cancellationToken).ConfigureAwait(false);

            ViewData["Search"] = queryParameters.Search;
            return View(result);
        }
    }
}
