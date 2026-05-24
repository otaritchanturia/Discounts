namespace Discounts.Application.Models.Auth
{
    public class AuthLoginResult
    {
        public bool Success => Errors.Count == 0;
        public List<string> Errors { get; set; } = new();
        public string? Token { get; set; }
    }
}