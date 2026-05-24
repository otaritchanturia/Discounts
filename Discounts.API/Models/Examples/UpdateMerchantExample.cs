using Discounts.Application.Models.Merchant;
using Swashbuckle.AspNetCore.Filters;

namespace Discounts.API.Models.Examples
{
    public class UpdateMerchantExample : IExamplesProvider<UpdateMerchantRequest>
    {
        public UpdateMerchantRequest GetExamples()
        {
            return new UpdateMerchantRequest
            {
                CompanyName = null,
                Description = null,
                LogoUrl = null,
                Address = null,
                PhoneNumber = null,
                UserName = null,
                Password = null,
                NewPassword = null,
                Email = null
            };
        }
    }
}
