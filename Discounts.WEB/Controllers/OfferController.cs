using System.Globalization;
using Discounts.Application.Models.Offer;
using Discounts.Application.Services.Abstractions;
using Discounts.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Discounts.WEB.Controllers
{
    public class OfferController : Controller
    {
        private readonly IOfferService _offerService;
        private readonly ICategoryService _categoryService;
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

        public OfferController(IOfferService offerService, ICategoryService categoryService)
        {
            _offerService = offerService;
            _categoryService = categoryService;
        }
        public IActionResult Index()
        {
            return View();
        }
        [Authorize(Roles ="Admin,Customer,Merchant")]
        [HttpGet]
        public async Task<IActionResult> OfferDetails(int id, CancellationToken cancellationToken)
        {
            var result = await _offerService.GetOfferWithDetailsAsync(id, cancellationToken).ConfigureAwait(false);

            return View(result);
        }
        [Authorize(Roles = "Merchant")]
        [HttpGet]
        public async Task<IActionResult> CreateOffer(CancellationToken cancellationToken)
        {
            ViewBag.Categories = await _categoryService.GetCategoriesAsync(cancellationToken).ConfigureAwait(false);
            return View();
        }

        [Authorize(Roles = "Merchant")]
        [HttpPost]
        public async Task<IActionResult> CreateOffer(CreateOfferRequest model, CancellationToken cancellationToken)
        {
            ViewBag.Categories = await _categoryService.GetCategoriesAsync(cancellationToken).ConfigureAwait(false);

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var profileIdClaim = User.Claims.FirstOrDefault(c => c.Type == "ProfileId")?.Value;
                if (!int.TryParse(profileIdClaim, NumberStyles.Integer, CultureInfo.InvariantCulture, out var profileId))
                {
                    return Forbid();
                }

                await _offerService.CreateOfferAsync(MerchantId,model, cancellationToken).ConfigureAwait(false);

                return RedirectToAction("Offers", "Merchant");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View(model);
            }

        }

        /// <summary>
        /// ///Requires help this HELP IT
        /// </summary>
        /// <param name="id"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        [Authorize(Roles = "Merchant")]
        [HttpGet]
        public async Task<IActionResult> EditOffer(int id, CancellationToken cancellationToken)
        {

            var offer = await _offerService.GetOfferWithDetailsAsync(id, cancellationToken).ConfigureAwait(false);

            var model = new UpdateOfferRequest
            {
                Title = offer.Title,
                Description = offer.Description,
                OriginalPrice = offer.OriginalPrice,
                DiscountedPrice = offer.DiscountedPrice,
                Quantity = offer.Quantity,
                StartDate = offer.StartDate,
                EndDate = offer.EndDate,
                ImageUrl = offer.ImageUrl,
                CategoryIds = offer.Categories.Select(c => c.Id).ToList()
            };

            ViewBag.Categories = await _categoryService.GetCategoriesAsync(cancellationToken).ConfigureAwait(false);
            ViewBag.OfferId = id;

            return View(model);
        }

        [Authorize(Roles = "Merchant")]
        [HttpPost]
        public async Task<IActionResult> EditOffer(int id, UpdateOfferRequest model, CancellationToken cancellationToken)
        {
            ViewBag.Categories = await _categoryService.GetCategoriesAsync(cancellationToken).ConfigureAwait(false);
            ViewBag.OfferId = id;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                await _offerService.UpdateOfferAsync(id,MerchantId, model, cancellationToken).ConfigureAwait(false);
                return RedirectToAction("Offers", "Merchant");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                TempData["Error"] = $"Update failed, {ex.Message}";
                return View(model);
            }
        }

        [Authorize(Roles = "Merchant")]
        [HttpPost]
        public async Task<IActionResult> DeleteOffer(int id,CancellationToken cancellationToken)
        {
            try
            {
                await _offerService.DeleteOfferAsync(id,cancellationToken).ConfigureAwait(false);
                return RedirectToAction("Offers", "Merchant");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                return RedirectToAction("Offers", "Merchant");
            }
        }

        [Authorize(Roles = "Admin,Merchant")]
        [HttpPost]
        public async Task<IActionResult> ChangeOfferStatus(int id, OfferStatus status, CancellationToken cancellationToken)
        {
            await _offerService.ChangeOfferStatusAsync(id, status, cancellationToken).ConfigureAwait(false);
            TempData["Success"] = "Offer status updated successfully";

            if (User.IsInRole("Admin"))
            {
                return RedirectToAction("Offers", "Admin");
            }
            else
            {
                return RedirectToAction("Offers", "Merchant");
            }
        }

    }
}
