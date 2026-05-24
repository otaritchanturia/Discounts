namespace Discounts.Application.Exceptions.Offer
{
    public class InvalidOfferException : Exception
    {
        public readonly string Code = "InvalidOffer";
        public InvalidOfferException()
        {
            
        }

        public InvalidOfferException(string msg) : base(msg) 
        {
            
        }
    }
}
