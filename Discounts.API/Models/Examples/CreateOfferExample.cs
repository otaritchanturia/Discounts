using Discounts.Application.Models.Offer;
using Swashbuckle.AspNetCore.Filters;

namespace Discounts.API.Models.Examples
{
    public class CreateOfferExample : IExamplesProvider<CreateOfferRequest>
    {
        public CreateOfferRequest GetExamples()
        {
            return new CreateOfferRequest
            {
                Title = "50% Phone discount",
                Description = "Good phone discount.",
                ImageUrl = "https://example.com/images/phone.jpg",
                OriginalPrice = 1200m,
                DiscountedPrice = 600m,
                Quantity = 50,
                StartDate = DateTime.UtcNow,
                EndDate = DateTime.UtcNow.AddDays(30),
                CategoryIds = new List<int> { 1,2 }
            };
        }
    }
}
