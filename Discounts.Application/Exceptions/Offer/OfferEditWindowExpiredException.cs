namespace Discounts.Application.Exceptions.Offer
{
    public class OfferEditWindowExpiredException : Exception
    {
        public readonly string Code = "OfferEditWindowExpired";

        public OfferEditWindowExpiredException() : base("Offer can be edited only for limited hours")
        {
            
        }
        public OfferEditWindowExpiredException(string msg) : base(msg)
        {
            
        }
    }
}
