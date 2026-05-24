namespace Discounts.Application.Exceptions
{
    public class MerchantNotFoundException : Exception
    {
        public readonly string Code = "MerchantNotFound";
        public MerchantNotFoundException(int id) : base($"Merchant with id: {id} not found")
        {
            
        }
    }
}
