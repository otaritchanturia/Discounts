namespace Discounts.Application.Exceptions.Purchase
{
    public class InsufficientBalanceException : Exception
    {
        public readonly string Code = "InsufficientBalance";
        public InsufficientBalanceException() : base("Balance is not enough for purchase")
        {
            
        }
    }
}
