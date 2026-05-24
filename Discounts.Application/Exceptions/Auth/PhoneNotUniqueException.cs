namespace Discounts.Application.Exceptions.Auth
{
    public class PhoneNotUniqueException : Exception
    {
        public readonly string Code = "PhoneNotUnique";
        public PhoneNotUniqueException() : base("User with this phone number already exists")
        {

        }

        public PhoneNotUniqueException(string phone) : base($"User with {phone} phone number already exists")
        {

        }
    }
}
