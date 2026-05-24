namespace Discounts.Application.Exceptions.Auth
{
    public class UserBlockFailureException :Exception
    {
        public readonly string Code = "UserBlockFailure";

        public UserBlockFailureException(string msg) : base(msg)
        {
            
        }
    }
}
