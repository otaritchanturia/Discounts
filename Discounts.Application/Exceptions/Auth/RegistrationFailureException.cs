namespace Discounts.Application.Exceptions.Auth
{
    public class RegistrationFailureException : Exception
    {
        public readonly string Code = "RegistrationFailure";
        public RegistrationFailureException() : base("Registration failed, try again.") 
        {
            
        }
        public RegistrationFailureException(string msg) : base(msg)
        {
            
        }
    }
}
