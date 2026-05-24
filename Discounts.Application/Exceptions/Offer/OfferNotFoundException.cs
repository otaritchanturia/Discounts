namespace Discounts.Application.Exceptions.Offer
{
    public class OfferNotFoundException : Exception
    {
        public readonly string Code = "OfferNotFound";
        public OfferNotFoundException(int id) : base($"Offer with id {id} not found")
        {
            
        }
    }
}
