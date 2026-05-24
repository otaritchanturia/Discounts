using Discounts.Application.Models.Offer;
using Swashbuckle.AspNetCore.Filters;

namespace Discounts.API.Models.Examples
{
    public class UpdateOfferExample : IExamplesProvider<UpdateOfferRequest>
    {
        public UpdateOfferRequest GetExamples()
        {
            return new UpdateOfferRequest
            {
                Title = null,
                Description = null,
                ImageUrl = null,
                OriginalPrice = null,
                DiscountedPrice = null,
                Quantity = null,
                StartDate = null,
                EndDate = null,
                CategoryIds = null,
            };
        }
    }
}
