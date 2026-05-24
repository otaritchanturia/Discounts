using Discounts.Application.Models.Customer;
using Swashbuckle.AspNetCore.Filters;

namespace Discounts.API.Models.Examples
{
    public class UpdateCustomerExample : IExamplesProvider<UpdateCustomerRequest>
    {
        public UpdateCustomerRequest GetExamples()
        {
            return new UpdateCustomerRequest()
            {
                FirstName = null,
                LastName = null,
                Identifier = null,
                PhoneNumber = null,
                UserName = null,
                Password = null,
                NewPassword = null,
                Email = null,
            };
        }
    }
}
