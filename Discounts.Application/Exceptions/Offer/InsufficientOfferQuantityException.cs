namespace Discounts.Application.Exceptions.Offer
{
    public class InsufficientOfferQuantityException : Exception
    {
        public readonly string Code = "InsufficientOfferQuantity";
        public InsufficientOfferQuantityException() : base("Insufficient Offer quantity")
        {
            
        }
        public InsufficientOfferQuantityException(string msg) : base(msg) 
        {
            
        }
    }
}
