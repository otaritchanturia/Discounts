using Discounts.Application.Models.Customer;
using Discounts.Application.Models.Merchant;
using Discounts.Application.Models.Offer;
using Discounts.Domain.Entities;
using Mapster;
using Microsoft.Extensions.DependencyInjection;

namespace Discounts.Application.Mapster
{
    public static class MapsterConfiguration
    {
        public static void RegisterMaps(this IServiceCollection services)
        {
            TypeAdapterConfig<UpdateCustomerRequest, Customer>
                .NewConfig()
                .IgnoreNullValues(true);

            TypeAdapterConfig<UpdateMerchantRequest, Merchant>
                .NewConfig()
                .IgnoreNullValues(true);

            TypeAdapterConfig<UpdateOfferRequest,Offer>
                .NewConfig()
                .IgnoreNullValues(true);

        }
    }
}
