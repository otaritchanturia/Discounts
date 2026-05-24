namespace Discounts.Application.Exceptions.Offer
{
    public class OfferNotInStateOfReturnException : Exception
    {
        public readonly string Code = "OfferNotInStateOfReturn";
        public OfferNotInStateOfReturnException(): base("Offer cannot be returned because it is expired or already used.") { }
        public OfferNotInStateOfReturnException(string msg) : base(msg)
        {
            
        }
    }
}
