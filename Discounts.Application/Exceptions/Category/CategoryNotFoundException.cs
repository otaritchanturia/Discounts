namespace Discounts.Application.Exceptions.Category
{
    public class CategoryNotFoundException : Exception
    {
        public readonly string Code = "CategoryNotFound";

        public CategoryNotFoundException(string msg) : base(msg)
        {
            
        }
        public CategoryNotFoundException(int id) : base($"Category with id: {id} not found")
        {

        } 
    }
}
