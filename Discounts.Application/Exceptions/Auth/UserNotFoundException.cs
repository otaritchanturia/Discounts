namespace Discounts.Application.Exceptions.Auth
{
    public class UserNotFoundException : Exception
    {
        public readonly string Code = "UserNotFound";
        public UserNotFoundException() : base("User was not found")
        {
            
        }
        public UserNotFoundException(int id) : base($"User with {id} id was not found")
        {
            
        }

    }
}
