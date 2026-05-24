namespace Discounts.Application.Models.Reservation
{
    public class CreateReservationRequest
    {
        public int OfferId { get; set; }
        public int Quantity { get; set; }
    }
}
