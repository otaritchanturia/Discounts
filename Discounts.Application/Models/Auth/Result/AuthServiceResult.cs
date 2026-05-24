namespace Discounts.Application.Models.Auth.Result
{
    public class AuthServiceResult
    {
        public bool Success => !Errors.Any();
        public List<string> Errors { get; set; } = new();
        public int UserId { get; private set; }
        public void AddError(string error)
        {
            Errors.Add(error);
        }

        public static AuthServiceResult Ok(int userId)
        {
            return new AuthServiceResult { UserId = userId };
        }

        public static AuthServiceResult Fail(params string[] errors)
        {
            return new AuthServiceResult
            {
                Errors = errors.ToList()
            };
        }
    }
}
