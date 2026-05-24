namespace Discounts.Application.Exceptions.Auth.UpdateFailure
{
    public class PhoneChangeFailureException : Exception
    {
        public readonly string Code = "PhoneChangeFailure";
        public PhoneChangeFailureException() : base("Phone failed to change")
        {

        }
    }
}
