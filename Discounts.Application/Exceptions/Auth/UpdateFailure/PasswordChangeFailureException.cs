namespace Discounts.Application.Exceptions.Auth.UpdateFailure
{
    public class PasswordChangeFailureException :Exception
    {
        public readonly string Code = "PasswordChangeFailure";
        public PasswordChangeFailureException() : base("Password failed to change")
        {
            
        }
    }
}
