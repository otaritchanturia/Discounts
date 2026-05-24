namespace Discounts.Application.Exceptions.Auth.UpdateFailure
{
    public class EmailChangeFailureException : Exception
    {
        public readonly string Code = "EmailChangeFailure";
        public EmailChangeFailureException() : base("Email failed to change")
        {

        }
    }
}
