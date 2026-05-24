namespace Discounts.Application.Models.Auth.Register
{
    public class MerchantRegisterModel : UserRegisterRequestModel
    {
        public string CompanyName { get; set; } = null!;
        public string Description { get; set; } = null!;
        public string LogoUrl { get; set; } = null!;
        public string Address { get; set; } = null!;
    }
}
