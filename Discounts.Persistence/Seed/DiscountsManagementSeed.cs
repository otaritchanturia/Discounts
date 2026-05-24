using System.Globalization;
using Discounts.Domain.Entities;
using Discounts.Domain.User;
using Discounts.Persistence.Context;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Discounts.Persistence.Seed
{
    public class DiscountsManagementSeed
    {
        public static async Task InitializeAsync(IServiceProvider service)
        {
            await using var scope = service.CreateAsyncScope();
            var scopedProvider = scope.ServiceProvider;
            var database = scopedProvider.GetRequiredService<DiscountsContext>();

            await MigrateAsync(database).ConfigureAwait(false);
            await SeedEverythingAsync(scopedProvider, database).ConfigureAwait(false);
        }

        private static async Task MigrateAsync(DiscountsContext context)
        {
            await context.Database.MigrateAsync().ConfigureAwait(false);
        }

        private static async Task SeedEverythingAsync(IServiceProvider service, DiscountsContext context)
        {
            await SeedRolesAsync(service).ConfigureAwait(false);

            await SeedGlobalSettingsAsync(context).ConfigureAwait(false);
            await context.SaveChangesAsync().ConfigureAwait(false);

            await SeedCategoriesAsync(context).ConfigureAwait(false);
            await context.SaveChangesAsync().ConfigureAwait(false);

            await SeedAdminUserAsync(service).ConfigureAwait(false);

            await SeedMerchantsAsync(service, context).ConfigureAwait(false);
            await SeedCustomersAsync(service, context).ConfigureAwait(false);

            await SeedOffersAsync(context).ConfigureAwait(false);

            await SeedReservationsAndPurchasesAsync(context).ConfigureAwait(false);
            await context.SaveChangesAsync().ConfigureAwait(false);
        }

        private static async Task SeedRolesAsync(IServiceProvider service)
        {
            using var scope = service.CreateScope();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<int>>>();
            string[] roles = { "Admin", "Merchant", "Customer" };

            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role).ConfigureAwait(false))
                {
                    await roleManager.CreateAsync(new IdentityRole<int>(role)).ConfigureAwait(false);
                }
            }
        }

        private static async Task SeedGlobalSettingsAsync(DiscountsContext context)
        {
            var defaultSettings = new Dictionary<string, string>
            {
                { "ReservationLimitMinutes", "30" },
                { "MerchantEditLimitHours", "24" }
            };

            foreach (var kvp in defaultSettings)
            {
                if (!await context.GlobalSettings.AnyAsync(s => s.Key == kvp.Key).ConfigureAwait(false))
                {
                    context.GlobalSettings.Add(new Domain.Entities.GlobalSettings
                    {
                        Key = kvp.Key,
                        Value = kvp.Value
                    });
                }
            }
        }

        private static async Task SeedCategoriesAsync(DiscountsContext context)
        {
            if (!await context.Categories.AnyAsync().ConfigureAwait(false))
            {
                context.Categories.AddRange(
                    new Category { Name = "Food" },
                    new Category { Name = "Tourism" },
                    new Category { Name = "Electronics" },
                    new Category { Name = "Healthcare" }
                );
            }
        }

        private static async Task SeedAdminUserAsync(IServiceProvider service)
        {
            using var scope = service.CreateScope();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var adminEmail = "admin@gmail.com";

            if (await userManager.FindByEmailAsync(adminEmail).ConfigureAwait(false) == null)
            {
                var admin = new AppUser
                {
                    UserName = adminEmail,
                    Email = adminEmail
                };

                await userManager.CreateAsync(admin, "Admin123!").ConfigureAwait(false);
                await userManager.AddToRoleAsync(admin, "Admin").ConfigureAwait(false);
            }
        }

        private static async Task SeedMerchantsAsync(IServiceProvider service, DiscountsContext context)
        {
            if (await context.Merchants.AnyAsync().ConfigureAwait(false)) return;

            using var scope = service.CreateScope();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

            var merchantUsers = new[]
            {
                new { Email = "merchant1@gmail.com", Company = "Pizza House", ImageUrl = "https://developers.elementor.com/docs/assets/img/elementor-placeholder-image.png" },
                new { Email = "merchant2@gmail.com", Company = "Tech Store", ImageUrl = "https://developers.elementor.com/docs/assets/img/elementor-placeholder-image.png" },

                new { Email = "merchant3@gmail.com", Company = "Green Pharmacy", ImageUrl = "https://developers.elementor.com/docs/assets/img/elementor-placeholder-image.png" },
                new { Email = "merchant4@gmail.com", Company = "Travel Tbilisi", ImageUrl = "https://developers.elementor.com/docs/assets/img/elementor-placeholder-image.png" },
                new { Email = "merchant5@gmail.com", Company = "Healthy Clinic", ImageUrl = "https://developers.elementor.com/docs/assets/img/elementor-placeholder-image.png" },
                new { Email = "merchant6@gmail.com", Company = "Gadget Galaxy", ImageUrl = "https://developers.elementor.com/docs/assets/img/elementor-placeholder-image.png" },
                new { Email = "merchant7@gmail.com", Company = "Sunset Tours", ImageUrl = "https://developers.elementor.com/docs/assets/img/elementor-placeholder-image.png" },
                new { Email = "merchant8@gmail.com", Company = "Burger Station", ImageUrl = "https://developers.elementor.com/docs/assets/img/elementor-placeholder-image.png" }
            };

            var g = 1;
            foreach (var m in merchantUsers)
            {
                if (await userManager.FindByEmailAsync(m.Email).ConfigureAwait(false) == null)
                {
                    var user = new AppUser
                    {
                        UserName = m.Email,
                        Email = m.Email
                    };

                    await userManager.CreateAsync(user, "Merchant123!").ConfigureAwait(false);
                    await userManager.AddToRoleAsync(user, "Merchant").ConfigureAwait(false);
                    await userManager.AddClaimAsync(
                        user,
                        new System.Security.Claims.Claim("ProfileId", g.ToString(CultureInfo.InvariantCulture))
                    ).ConfigureAwait(false);

                    g++;

                    context.Merchants.Add(new Merchant
                    {
                        UserId = user.Id,
                        CompanyName = m.Company,
                        Description = $"{m.Company} Description",
                        LogoUrl = m.ImageUrl,
                        Address = "Tbilisi, Georgia",
                        CreatedAt = DateTime.UtcNow,
                        Status = Domain.Enums.AccountStatus.Active,
                        Balance = 12500
                    });
                }
            }

            await context.SaveChangesAsync().ConfigureAwait(false);
        }

        private static async Task SeedCustomersAsync(IServiceProvider service, DiscountsContext context)
        {
            if (await context.Customers.AnyAsync().ConfigureAwait(false)) return;

            using var scope = service.CreateScope();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

            for (var i = 1; i <= 3; i++)
            {
                var email = $"customer{i}@gmail.com";

                if (await userManager.FindByEmailAsync(email).ConfigureAwait(false) == null)
                {
                    var user = new AppUser
                    {
                        UserName = email,
                        Email = email
                    };

                    await userManager.CreateAsync(user, "Customer123!").ConfigureAwait(false);
                    await userManager.AddClaimAsync(
                        user,
                        new System.Security.Claims.Claim("ProfileId", i.ToString(CultureInfo.InvariantCulture))
                    ).ConfigureAwait(false);
                    await userManager.AddToRoleAsync(user, "Customer").ConfigureAwait(false);

                    context.Customers.Add(new Customer
                    {
                        UserId = user.Id,
                        FirstName = $"Customer{i}",
                        LastName = "Test",
                        Identifier = $"ID00{i}",
                        Balance = 2000,
                        CreatedAt = DateTime.UtcNow,
                        Status = Domain.Enums.AccountStatus.Active,
                        ImageUrl = "https://developers.elementor.com/docs/assets/img/elementor-placeholder-image.png"

                    });
                }
            }

            await context.SaveChangesAsync().ConfigureAwait(false);
        }

        private static async Task SeedOffersAsync(DiscountsContext context)
        {
            if (await context.Offers.AnyAsync().ConfigureAwait(false)) return;

            var merchants = await context.Merchants.OrderBy(m => m.Id).ToListAsync().ConfigureAwait(false);
            var categories = await context.Categories.ToListAsync().ConfigureAwait(false);

            if (merchants.Count == 0 || categories.Count == 0) return;

            var foodCategoryId = categories.First(c => c.Name == "Food").Id;
            var tourismCategoryId = categories.First(c => c.Name == "Tourism").Id;
            var electronicsCategoryId = categories.First(c => c.Name == "Electronics").Id;
            var healthcareCategoryId = categories.First(c => c.Name == "Healthcare").Id;

            var offers = new List<Offer>
            {
                new Offer
                {
                    MerchantId = merchants[0].Id,
                    Title = "50% Off Pizza",
                    Description = "Large pizza discount",
                    ImageUrl = "https://developers.elementor.com/docs/assets/img/elementor-placeholder-image.png",
                    OriginalPrice = 40,
                    DiscountedPrice = 20,
                    Quantity = 100,
                    StartDate = DateTime.UtcNow,
                    EndDate = DateTime.UtcNow.AddDays(30),
                    Status = Domain.Enums.OfferStatus.Approved,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new Offer
                {
                    MerchantId = merchants[1].Id,
                    Title = "Gaming Laptop Discount",
                    Description = "High performance gaming laptop",
                    ImageUrl = "https://developers.elementor.com/docs/assets/img/elementor-placeholder-image.png",
                    OriginalPrice = 3000,
                    DiscountedPrice = 2500,
                    Quantity = 50,
                    StartDate = DateTime.UtcNow,
                    EndDate = DateTime.UtcNow.AddDays(15),
                    Status = Domain.Enums.OfferStatus.Approved,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new Offer
                {
                    MerchantId = merchants[0].Id,
                    Title = "Family Pizza Combo Deal",
                    Description = "2 large pizzas + drinks combo",
                    ImageUrl = "https://developers.elementor.com/docs/assets/img/elementor-placeholder-image.png",
                    OriginalPrice = 90,
                    DiscountedPrice = 59,
                    Quantity = 70,
                    StartDate = DateTime.UtcNow.AddDays(-1),
                    EndDate = DateTime.UtcNow.AddDays(25),
                    Status = Domain.Enums.OfferStatus.Approved,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },

                new Offer
                {
                    MerchantId = merchants[2].Id,
                    Title = "Vitamin Bundle - 30% Off",
                    Description = "Multivitamin + Omega 3 bundle discount",
                    ImageUrl = "https://developers.elementor.com/docs/assets/img/elementor-placeholder-image.png",
                    OriginalPrice = 120,
                    DiscountedPrice = 84,
                    Quantity = 200,
                    StartDate = DateTime.UtcNow,
                    EndDate = DateTime.UtcNow.AddDays(20),
                    Status = Domain.Enums.OfferStatus.Approved,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new Offer
                {
                    MerchantId = merchants[3].Id,
                    Title = "Old Tbilisi Walking Tour",
                    Description = "Guided walking tour in Old Tbilisi",
                    ImageUrl = "https://developers.elementor.com/docs/assets/img/elementor-placeholder-image.png",
                    OriginalPrice = 80,
                    DiscountedPrice = 55,
                    Quantity = 150,
                    StartDate = DateTime.UtcNow,
                    EndDate = DateTime.UtcNow.AddDays(45),
                    Status = Domain.Enums.OfferStatus.Approved,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new Offer
                {
                    MerchantId = merchants[4].Id,
                    Title = "Dental Checkup + Cleaning",
                    Description = "Basic checkup and cleaning package",
                    ImageUrl = "https://developers.elementor.com/docs/assets/img/elementor-placeholder-image.png",
                    OriginalPrice = 250,
                    DiscountedPrice = 175,
                    Quantity = 100,
                    StartDate = DateTime.UtcNow,
                    EndDate = DateTime.UtcNow.AddDays(30),
                    Status = Domain.Enums.OfferStatus.Approved,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new Offer
                {
                    MerchantId = merchants[5].Id,
                    Title = "Wireless Headphones Deal",
                    Description = "Noise-reducing wireless headphones",
                    ImageUrl = "https://developers.elementor.com/docs/assets/img/elementor-placeholder-image.png",
                    OriginalPrice = 350,
                    DiscountedPrice = 279,
                    Quantity = 120,
                    StartDate = DateTime.UtcNow.AddDays(-2),
                    EndDate = DateTime.UtcNow.AddDays(18),
                    Status = Domain.Enums.OfferStatus.Approved,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new Offer
                {
                    MerchantId = merchants[6].Id,
                    Title = "Kazbegi Day Trip",
                    Description = "Round trip tour to Kazbegi + guide",
                    ImageUrl = "https://developers.elementor.com/docs/assets/img/elementor-placeholder-image.png",
                    OriginalPrice = 180,
                    DiscountedPrice = 129,
                    Quantity = 90,
                    StartDate = DateTime.UtcNow,
                    EndDate = DateTime.UtcNow.AddDays(40),
                    Status = Domain.Enums.OfferStatus.Approved,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new Offer
                {
                    MerchantId = merchants[7].Id,
                    Title = "Burger + Fries Combo",
                    Description = "Classic burger with fries & drink",
                    ImageUrl = "https://developers.elementor.com/docs/assets/img/elementor-placeholder-image.png",
                    OriginalPrice = 35,
                    DiscountedPrice = 24,
                    Quantity = 300,
                    StartDate = DateTime.UtcNow,
                    EndDate = DateTime.UtcNow.AddDays(21),
                    Status = Domain.Enums.OfferStatus.Approved,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },

                new Offer
                {
                    MerchantId = merchants[1].Id,
                    Title = "Smartphone Screen Protector Pack",
                    Description = "3-pack tempered glass protectors",
                    ImageUrl = "https://developers.elementor.com/docs/assets/img/elementor-placeholder-image.png",
                    OriginalPrice = 45,
                    DiscountedPrice = 29,
                    Quantity = 500,
                    StartDate = DateTime.UtcNow.AddDays(-3),
                    EndDate = DateTime.UtcNow.AddDays(10),
                    Status = Domain.Enums.OfferStatus.Approved,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new Offer
                {
                    MerchantId = merchants[5].Id,
                    Title = "Smartwatch Weekend Sale",
                    Description = "Fitness smartwatch limited-time offer",
                    ImageUrl = "https://developers.elementor.com/docs/assets/img/elementor-placeholder-image.png",
                    OriginalPrice = 420,
                    DiscountedPrice = 339,
                    Quantity = 80,
                    StartDate = DateTime.UtcNow,
                    EndDate = DateTime.UtcNow.AddDays(7),
                    Status = Domain.Enums.OfferStatus.Approved,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new Offer
                {
                    MerchantId = merchants[2].Id,
                    Title = "Flu Care Kit",
                    Description = "Seasonal kit: vitamins + thermometer",
                    ImageUrl = "https://developers.elementor.com/docs/assets/img/elementor-placeholder-image.png",
                    OriginalPrice = 95,
                    DiscountedPrice = 69,
                    Quantity = 160,
                    StartDate = DateTime.UtcNow,
                    EndDate = DateTime.UtcNow.AddDays(14),
                    Status = Domain.Enums.OfferStatus.Approved,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new Offer
                {
                    MerchantId = merchants[4].Id,
                    Title = "Health Check Package",
                    Description = "Blood test + doctor consultation bundle",
                    ImageUrl = "https://developers.elementor.com/docs/assets/img/elementor-placeholder-image.png",
                    OriginalPrice = 500,
                    DiscountedPrice = 399,
                    Quantity = 60,
                    StartDate = DateTime.UtcNow.AddDays(-5),
                    EndDate = DateTime.UtcNow.AddDays(25),
                    Status = Domain.Enums.OfferStatus.Approved,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new Offer
                {
                    MerchantId = merchants[3].Id,
                    Title = "Wine Region Tour (Kakheti)",
                    Description = "Kakheti tour with tasting (non-alcoholic options available)",
                    ImageUrl = "https://developers.elementor.com/docs/assets/img/elementor-placeholder-image.png",
                    OriginalPrice = 220,
                    DiscountedPrice = 169,
                    Quantity = 75,
                    StartDate = DateTime.UtcNow.AddDays(2),
                    EndDate = DateTime.UtcNow.AddDays(60),
                    Status = Domain.Enums.OfferStatus.Approved,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },

                new Offer
                {
                    MerchantId = merchants[0].Id,
                    Title = "60% Off Pizza (Expired)",
                    Description = "Huge discount (expired offer sample)",
                    ImageUrl = "https://developers.elementor.com/docs/assets/img/elementor-placeholder-image.png",
                    OriginalPrice = 150,
                    DiscountedPrice = 60,
                    Quantity = 0,
                    StartDate = DateTime.UtcNow.AddDays(-60),
                    EndDate = DateTime.UtcNow.AddDays(-30),
                    Status = Domain.Enums.OfferStatus.Expired,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new Offer
                {
                    MerchantId = merchants[7].Id,
                    Title = "Healthy Lunch Bowl",
                    Description = "Protein bowl + juice combo",
                    ImageUrl = "https://developers.elementor.com/docs/assets/img/elementor-placeholder-image.png",
                    OriginalPrice = 30,
                    DiscountedPrice = 22,
                    Quantity = 220,
                    StartDate = DateTime.UtcNow,
                    EndDate = DateTime.UtcNow.AddDays(28),
                    Status = Domain.Enums.OfferStatus.Approved,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                }
            };

            context.Offers.AddRange(offers);
            await context.SaveChangesAsync().ConfigureAwait(false);

            context.OfferCategories.AddRange(
                new OfferCategory { OfferId = offers[0].Id, CategoryId = foodCategoryId },

                new OfferCategory { OfferId = offers[1].Id, CategoryId = electronicsCategoryId },

                new OfferCategory { OfferId = offers[2].Id, CategoryId = foodCategoryId },
                new OfferCategory { OfferId = offers[2].Id, CategoryId = tourismCategoryId },

                new OfferCategory { OfferId = offers[3].Id, CategoryId = healthcareCategoryId },

                new OfferCategory { OfferId = offers[4].Id, CategoryId = tourismCategoryId },

                new OfferCategory { OfferId = offers[5].Id, CategoryId = healthcareCategoryId },

                new OfferCategory { OfferId = offers[6].Id, CategoryId = electronicsCategoryId },

                new OfferCategory { OfferId = offers[7].Id, CategoryId = tourismCategoryId },
                new OfferCategory { OfferId = offers[7].Id, CategoryId = foodCategoryId },

                new OfferCategory { OfferId = offers[8].Id, CategoryId = foodCategoryId },

                new OfferCategory { OfferId = offers[9].Id, CategoryId = electronicsCategoryId },

                new OfferCategory { OfferId = offers[10].Id, CategoryId = electronicsCategoryId },
                new OfferCategory { OfferId = offers[10].Id, CategoryId = healthcareCategoryId },

                new OfferCategory { OfferId = offers[11].Id, CategoryId = healthcareCategoryId },
                new OfferCategory { OfferId = offers[11].Id, CategoryId = electronicsCategoryId },

                new OfferCategory { OfferId = offers[12].Id, CategoryId = healthcareCategoryId },

                new OfferCategory { OfferId = offers[13].Id, CategoryId = tourismCategoryId },
                new OfferCategory { OfferId = offers[13].Id, CategoryId = foodCategoryId },

                new OfferCategory { OfferId = offers[14].Id, CategoryId = foodCategoryId }
            );

            await context.SaveChangesAsync().ConfigureAwait(false);
        }

        private static async Task SeedReservationsAndPurchasesAsync(DiscountsContext context)
        {
            if (await context.Purchases.AnyAsync().ConfigureAwait(false)) return;

            var customer = await context.Customers.OrderBy(c => c.Id).FirstOrDefaultAsync().ConfigureAwait(false);
            var offers = await context.Offers.OrderBy(o => o.Id).Take(2).ToListAsync().ConfigureAwait(false);

            if (customer == null || offers.Count == 0) return;

            var offer1 = offers[0];
            var offer2 = offers.Count > 1 ? offers[1] : offers[0];

            context.Reservations.Add(new Reservation
            {
                OfferId = offer1.Id,
                CustomerId = customer.Id,
                ReservedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(30),
                IsCompleted = false,
                PurchaseTotal = 100,
                Quantity = 5
            });

            context.Purchases.Add(new Purchase
            {
                OfferId = offer1.Id,
                CustomerId = customer.Id,
                PurchaseDate = DateTime.UtcNow,
                CouponCode = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(),
                PurchaseTotal = 300,
                Quantity = 15
            });

            context.Purchases.Add(new Purchase
            {
                OfferId = offer2.Id,
                CustomerId = customer.Id,
                PurchaseDate = DateTime.UtcNow,
                CouponCode = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(),
                PurchaseTotal = 2400,
                Quantity = 40
            });
        }
    }
}
