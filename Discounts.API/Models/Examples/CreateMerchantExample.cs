using Discounts.Application.Models.Auth.Register;
using Swashbuckle.AspNetCore.Filters;

namespace Discounts.API.Models.Examples
{
    public class CreateMerchantExample : IExamplesProvider<MerchantRegisterModel>
    {
        public MerchantRegisterModel GetExamples()
        {
            return new MerchantRegisterModel()
            {
                UserName = "merchant125",
                Password = "Merchant123!",
                ConfirmPassword = "Merchant123!",
                Email = "merchant125@gmail.com",
                PhoneNumber = "599123457",
                CompanyName = "Tech Solutions LLC",
                Description = "We provide high quality electronics and smart devices with competitive discounts.",
                LogoUrl = "https://example.com/logos/techsolutions.png",
                Address = "Gldani a"
            };
        }
    }
}
