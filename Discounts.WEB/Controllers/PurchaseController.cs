using Discounts.Application.Models.Purchase;
using Discounts.Application.Services.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Discounts.WEB.Controllers
{
    public class PurchaseController : Controller
    {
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

        public PurchaseController(IPurchaseService purchaseService)
        {
            _purchaseService = purchaseService;
        }
        public IActionResult Index()
        {
            return View();
        }

        [Authorize(Roles ="Customer")]
        [HttpPost]
        public async Task<IActionResult> CreatePurchase(int id,int quantity,CancellationToken cancellationToken)
        {
            var purchase = new CreatePurchaseRequest()
            {
                OfferId = id,
                Quantity = quantity
            };

            try
            {
                await _purchaseService.CreatePurchaseAsync(purchase, CustomerId, cancellationToken).ConfigureAwait(false);
                return RedirectToAction("Offers", "Customer");
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction("Offers", "Customer");
            }

        }

        [Authorize(Roles = "Customer")]
        [HttpPost]
        public async Task<IActionResult> PurchaseFromReservation(int reservationId,int quantity,CancellationToken cancellationToken)
        {
            try
            {
                await _purchaseService.PurchaseFromReservation(reservationId, CustomerId, cancellationToken).ConfigureAwait(false);
                TempData["Success"] = "successfully bought from reservation";
                return RedirectToAction("Reservations", "Customer");
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction("Reservations", "Customer");
            }
        }
    }
}
