namespace Discounts.Application.Exceptions.Offer
{
    public class MerchantHasOngoingOfferException : Exception
    {
        public readonly string Code = "MerchantHasOngoingOffer";
        public MerchantHasOngoingOfferException(string msg) : base(msg)
        {
            
        }
    }
}
