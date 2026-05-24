namespace Discounts.Application.Models.Error
{
    public class ErrorResponse
    {
        public string Message { get; set; } = string.Empty;
        public string ErrorCode { get; set; } = string.Empty;
        public int StatusCode { get; set; }
        public DateTime Timestamp { get; set; }
        public Dictionary<string, string[]>? Details { get; set; }

        public ErrorResponse()
        {
            Timestamp = DateTime.UtcNow;
        }

        public ErrorResponse(string message, int statusCode, string errorCode = "GENERAL_ERROR")
        {
            Message = message;
            StatusCode = statusCode;
            ErrorCode = errorCode;
            Timestamp = DateTime.UtcNow;
        }
    }
}
