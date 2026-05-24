namespace Discounts.Application.Exceptions.Auth
{
    public class UsernameNotUniqueException : Exception
    {
        public readonly string Code = "UsernameNotUnique";
        public UsernameNotUniqueException() : base("User with this username already exists")
        {

        }

        public UsernameNotUniqueException(string username) : base($"User with {username} already exists")
        {

        }
    }
}
