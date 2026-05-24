using Discounts.Domain.Entities;
using Discounts.Domain.User;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Discounts.Persistence.Context
{
    public class DiscountsContext : IdentityDbContext<AppUser, IdentityRole<int>,int>
    {
        #region DbSets
        public DbSet<Merchant> Merchants { get; set; } = null!;
        public DbSet<Customer> Customers { get; set; } = null!;
        public DbSet<Category> Categories { get; set; } = null!;
        public DbSet<Offer> Offers { get; set; } = null!;
        public DbSet<OfferCategory> OfferCategories { get; set; } = null!;
        public DbSet<Purchase> Purchases { get; set; } = null!;
        public DbSet<Reservation> Reservations { get; set; } = null!;
        public DbSet<GlobalSettings> GlobalSettings { get; set; } = null!;
        #endregion

        #region ctor
        public DiscountsContext(DbContextOptions<DiscountsContext> options):base(options) {}
        #endregion

        #region OnModel
        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            builder.ApplyConfigurationsFromAssembly(typeof(DiscountsContext).Assembly);
        }
        #endregion
    }
}