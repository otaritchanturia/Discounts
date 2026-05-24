using Discounts.Application.Repositories;
using Discounts.Application.Services.Abstractions;
using Discounts.Application.Services.Helper;
using Discounts.Application.Services.Implementations;
using Discounts.Domain.Entities;
using Discounts.Infrastructure;
using Discounts.Infrastructure.Repositories;
using Discounts.Persistence.Context;
using Discounts.Workers.Workers;
using Microsoft.EntityFrameworkCore;

var configuration = new ConfigurationBuilder()
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .Build();

try
{
    await CreateHostBuilder(args, configuration).Build().RunAsync();
}
catch (Exception ex)
{
    Console.WriteLine($"Application failed to start: {ex.Message}");
    throw;
}

static IHostBuilder CreateHostBuilder(string[] args, IConfiguration configuration) =>
    Host.CreateDefaultBuilder(args)
        .UseWindowsService()
        .ConfigureServices((hostContext, services) =>
        {
            services.AddDbContext<DiscountsContext>(options =>
                options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));

            services.AddMemoryCache();

            services.AddScoped<ICategoryRepository, CategoryRepository>();
            services.AddScoped<IUserRepository<Merchant>, MerchantRepository>();
            services.AddScoped<IOfferRepository, OfferRepository>();
            services.AddScoped<IPurchaseRepository, PurchaseRepository>();
            services.AddScoped<IUserRepository<Customer>, CustomerRepository>();
            services.AddScoped<IGlobalSettingsRepository, GlobalSettingsRepository>();
            services.AddScoped<IReservationRepository, ReservationRepository>();

            services.AddScoped<ICategoryService, CategoryService>();
            services.AddScoped<IGlobalSettingsService, GlobalSettingsService>();
            services.AddScoped<IReservationService, ReservationService>();
            services.AddScoped<IOfferService, OfferService>();

            services.AddSingleton<IClock, SystemClock>();
            services.AddSingleton<ICouponCodeGenerator, CouponCodeGenerator>();

            services.AddScoped<IUnitOfWork, UnitOfWork>();

            services.AddHostedService<ReservationCleanupWorker>();
            services.AddHostedService<OfferExpirationWorker>();
        });
