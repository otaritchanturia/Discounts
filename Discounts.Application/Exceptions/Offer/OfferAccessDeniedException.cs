namespace Discounts.Application.Exceptions.Offer
{
    public class OfferAccessDeniedException : Exception
    {
        public readonly string Code = "OfferAccessDenied";

        public OfferAccessDeniedException() : base("Access denied, Not your offer.")
        {
            
        }
    }
}
