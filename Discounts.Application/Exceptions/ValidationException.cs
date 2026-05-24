namespace Discounts.Application.Exceptions
{
    public class ValidationException : Exception
    {
        public readonly string Code = "ValidationFailed";
        public Dictionary<string, string[]> Errors { get; }

        public ValidationException(Dictionary<string, string[]> errors)
            : base("One or more validation failures have occurred.")
        {
            Errors = errors;
        }
    }
}
