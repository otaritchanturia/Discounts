using Discounts.Application.Models.Auth.Register;
using Discounts.Application.Models.Pagination;
using Discounts.Application.Services.Abstractions;
using Discounts.WEB.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Discounts.WEB.Controllers
{
    public class MerchantController : Controller
    {
        private readonly IMerchantService _merchantService;
        private readonly IPurchaseService _purchaseService;
        private readonly IOfferService _offerService;
        private readonly IGlobalSettingsService _globalSettingsService;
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

        public MerchantController(IMerchantService merchantService, IPurchaseService purchaseService,IOfferService offerService,IGlobalSettingsService globalSettingsService)
        {
            _merchantService = merchantService;
            _purchaseService = purchaseService;
            _offerService = offerService;
            _globalSettingsService = globalSettingsService;
        }

        public IActionResult Index()
        {
            return View();
        }

        [Authorize(Roles = "Merchant")]
        [HttpGet]
        public async Task<IActionResult> Dashboard(CancellationToken cancellationToken)
        {
            var viewModel = new MerchantDashboardViewModel();
            var result = await _offerService.GenerateOfferStatisticsAsync(MerchantId, cancellationToken).ConfigureAwait(false);
            var merchant = await _merchantService.GetMerchantAsync(MerchantId,cancellationToken).ConfigureAwait(false);

            viewModel.CompanyName = merchant.CompanyName;
            viewModel.CreatedAt = merchant.CreatedAt;

            viewModel.TotalSales = result.ActiveRevenue + result.ExpiredRevenue;
            viewModel.ActiveOffers = result.ActiveCount;
            viewModel.ExpiredOffers = result.ExpiredCount;
            viewModel.ActiveOffersRevenue = result.ActiveRevenue;
            viewModel.ExpiredOffersRevenue = result.ExpiredRevenue;
            viewModel.LogoUrl = merchant.LogoUrl;
            viewModel.Balance = merchant.Balance;

            return View(viewModel);
        }

        public IActionResult Register()
        {
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> Register(MerchantRegisterModel model, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                await _merchantService.RegisterMerchantAsync(model, cancellationToken).ConfigureAwait(false);
                TempData["Success"] = "Customer registered";
                return RedirectToAction("Login", "Account");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View(model);
            }
        }

        [Authorize(Roles = "Merchant")]
        [HttpGet]
        public async Task<IActionResult> Offers(QueryParameters queryParameters,CancellationToken cancellationToken)
        {
            var result = await _offerService.GetOffersByMerchantIdWithSearchSortingWithDetailsPaginatedAsync(MerchantId, queryParameters,cancellationToken).ConfigureAwait(false);
            if (queryParameters.Search != null)
            {
                ViewData["Search"] = queryParameters.Search;
            }

            ViewBag.EditLimitHour = await _globalSettingsService.GetMerchantEditLimitHoursAsync(cancellationToken).ConfigureAwait(false);

            return View(result);
        }

        [Authorize(Roles = "Merchant")]
        [HttpGet]
        public async Task<IActionResult> Sales(QueryParameters queryParameters,CancellationToken cancellationToken)
        {
            var result = await _purchaseService.GetPurchasesByMerchantWithDetailsAsync(MerchantId, queryParameters, cancellationToken).ConfigureAwait(false);

            return View(result);
        }

    }
}
