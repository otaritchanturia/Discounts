namespace Discounts.Application.Exceptions.Purchase
{
    public class PurchaseNotFoundException : Exception
    {
        public readonly string Code = "PurchaseNotFound";

        public PurchaseNotFoundException(int id) : base($"Purchase with id: {id} not found")
        {

        }
    }
}
