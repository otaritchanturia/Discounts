namespace Discounts.Application.Exceptions.Auth
{
    public class IdentifierNotUniqueException : Exception
    {
        public readonly string Code = "IdentifierNotUnique";
        public IdentifierNotUniqueException() : base("User with this identifier already exists")
        {
            
        }

        public IdentifierNotUniqueException(string identifier ) : base($"User with {identifier} identifier already exists")
        {
            
        }
    }
}
