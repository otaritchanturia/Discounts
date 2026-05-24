namespace Discounts.Application.Exceptions.Reservation
{
    public class ReservationNotFoundException : Exception
    {
        public readonly string Code = "ReservationNotFound";
        public ReservationNotFoundException(int id) : base($"Reservation with id {id} not found")
        {
            
        }
    }
}
