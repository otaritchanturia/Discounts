namespace Discounts.Application.Models.Merchant
{
    public class UpdateMerchantRequest
    {
        public string? CompanyName { get; set; }
        public string? Description { get; set; }
        public string? LogoUrl { get; set; }
        public string? Address { get; set; }
        public string? PhoneNumber { get; set; }
        public string? UserName { get; set; } 
        public string? Password { get; set; }
        public string? NewPassword { get; set; }
        public string? Email { get; set; }
    }
}
