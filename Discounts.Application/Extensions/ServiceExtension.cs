using Discounts.Application.Services.Abstractions;
using Discounts.Application.Services.Helper;
using Discounts.Application.Services.Implementations;
using Microsoft.Extensions.DependencyInjection;

namespace Discounts.Application.Extensions
{
    public static class ServiceExtensions
    {
        public static void AddServices(this IServiceCollection services)
        {
            //Services
            services.AddScoped<ICategoryService, CategoryService>();
            services.AddScoped<IGlobalSettingsService, GlobalSettingsService>();
            services.AddScoped<IPurchaseService, PurchaseService>();
            services.AddScoped<IReservationService, ReservationService>();
            services.AddScoped<IOfferService, OfferService>();
            services.AddScoped<ICustomerService, CustomerService>();
            services.AddScoped<IMerchantService, MerchantService>();

            services.AddSingleton<IClock, SystemClock>();
            services.AddSingleton<ICouponCodeGenerator, CouponCodeGenerator>();
        }
    }
}
