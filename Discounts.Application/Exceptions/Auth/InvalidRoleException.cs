namespace Discounts.Application.Exceptions.Auth
{
    public class InvalidRoleException : Exception
    {
        public readonly string Code = "InvalidRole";
        public InvalidRoleException()
        {
            
        }

        public InvalidRoleException(string msg) : base(msg)
        {
            
        }
    }
}
