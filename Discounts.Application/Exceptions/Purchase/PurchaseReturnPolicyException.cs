namespace Discounts.Application.Exceptions.Purchase
{
    public class PurchaseReturnPolicyException : Exception
    {
        public readonly string Code = "PurchaseReturnPolicy";
        public PurchaseReturnPolicyException() : base("Purchase can be returned 7 days before offer expiration")
        {
            
        }

        public PurchaseReturnPolicyException(string msg) : base(msg)
        {
            
        }
    }
}
