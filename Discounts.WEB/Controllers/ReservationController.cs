using System.Globalization;
using Discounts.Application.Models.Reservation;
using Discounts.Application.Services.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Discounts.WEB.Controllers
{
    public class ReservationController : Controller
    {
        private readonly IReservationService _reservationService;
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

        public ReservationController(IReservationService reservationService)
        {
            _reservationService = reservationService;
        }

        public IActionResult Index()
        {
            return View();
        }

        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> CreateReservation(int id,int quantity,CancellationToken cancellationToken)
        {
            var profileIdClaim = User.Claims.FirstOrDefault(c => c.Type == "ProfileId")?.Value;
            if (!int.TryParse(profileIdClaim, NumberStyles.Integer, CultureInfo.InvariantCulture, out var profileId))
            {
                return Forbid();
            }

            var model = new CreateReservationRequest()
            {
                OfferId = id,
                Quantity = quantity
            };

            try
            {
                await _reservationService.CreateReservationAsync(CustomerId,model, cancellationToken).ConfigureAwait(false);
                TempData["Success"] = "Successfully reserved";
                return RedirectToAction("Offers", "Customer");
            }
            catch
            {
                TempData["Error"] = "Error occured when trying to reserve";
                return RedirectToAction("Offers", "Customer");
            }
        }

        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> DeleteReservation(int id,CancellationToken cancellationToken)
        {
            await _reservationService.DeleteReservationAsync(id,cancellationToken).ConfigureAwait(false);

            return RedirectToAction("Reservations","Customer");
        }
    }
}
