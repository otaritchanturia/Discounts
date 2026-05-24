using Discounts.Application.Repositories;
using Discounts.Application.Services.Abstractions;
using Discounts.Domain.Entities;
using Discounts.Infrastructure.Repositories;
using Discounts.Infrastructure.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Discounts.Infrastructure.Extensions
{
    public static class RepositoryExtension
    {
        public static void AddRepoServices(this IServiceCollection services)
        {
            //Services
            services.AddScoped<IUserService, UserService>();
            //Repository
            services.AddScoped<ICategoryRepository, CategoryRepository>();
            services.AddScoped<IUserRepository<Merchant>,MerchantRepository>();
            services.AddScoped<IOfferRepository, OfferRepository>();
            services.AddScoped<IPurchaseRepository, PurchaseRepository>();
            services.AddScoped<IUserRepository<Customer>, CustomerRepository>();
            services.AddScoped<IGlobalSettingsRepository, GlobalSettingsRepository>();
            services.AddScoped<IReservationRepository, ReservationRepository>();

            //UOW
            services.AddScoped<IUnitOfWork,UnitOfWork>();


        }
    }
}
