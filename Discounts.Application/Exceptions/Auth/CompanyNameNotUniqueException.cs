namespace Discounts.Application.Exceptions.Auth
{
    public class CompanyNameNotUniqueException : Exception
    {
        public readonly string Code = "CompanyNameNotUnique";
        public CompanyNameNotUniqueException() : base("Company with this name already exists")
        {

        }

        public CompanyNameNotUniqueException(string identifier) : base($"Company with this name : {identifier} already exists")
        {

        }
    }
}
