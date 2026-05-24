namespace Discounts.Application.Exceptions.Reservation
{
    public class ReservationAccessDeniedException : Exception
    {
        public readonly string Code = "ReservationAccessDenied";

        public ReservationAccessDeniedException() : base("Access denied, not your reservation.")
        {
            
        }
    }
}
