namespace Discounts.Application.Exceptions.Category
{
    public class CategoryNotUniqueException : Exception
    {
        public readonly string Code = "CategoryNotUnique";
        public CategoryNotUniqueException(string name) : base($"Category with name: {name} already exists")
        {

        }
    }
}
