namespace Discounts.Application.Exceptions.Auth
{
    public class LoginFailureException : Exception
    {
        public readonly string Code = "LoginFailure";
        public LoginFailureException(string msg) : base(msg)
        {
        }
    }
}
