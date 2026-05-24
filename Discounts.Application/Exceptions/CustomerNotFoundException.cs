namespace Discounts.Application.Exceptions
{
    public class CustomerNotFoundException : Exception
    {
        public readonly string Code = "CustomerNotFound";
        public CustomerNotFoundException(int id) : base($"Customer with id {id} not found")
        {

        }
    }
}
