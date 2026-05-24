using Discounts.Application.Models.Auth.Register;
using Swashbuckle.AspNetCore.Filters;

namespace Discounts.API.Models.Examples
{
    public class CreateCustomerExample : IExamplesProvider<CustomerRegisterModel>
    {
        public CustomerRegisterModel GetExamples()
        {
            return new CustomerRegisterModel()
            {
                UserName = "customer125",
                Password = "Merchant123!",
                ConfirmPassword = "Customer123!",
                Email = "customer125@gmail.com",
                PhoneNumber = "555123456",
                FirstName = "Giorgi",
                LastName = "Giorgadze",
                Identifier = "12345678901"
            };
        }
    }
}
