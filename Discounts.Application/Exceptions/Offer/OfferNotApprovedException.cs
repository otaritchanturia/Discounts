namespace Discounts.Application.Exceptions.Offer
{
    public class OfferNotApprovedException : Exception
    {
        public readonly string Code = "OfferNotApproved";

        public OfferNotApprovedException() : base("Offer is not approved")
        {
            
        }
        public OfferNotApprovedException(string msg) : base(msg)
        {
            
        }
    }
}
