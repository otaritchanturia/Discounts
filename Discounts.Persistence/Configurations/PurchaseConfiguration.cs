using Discounts.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Discounts.Persistence.Configurations
{
    public class PurchaseConfiguration : IEntityTypeConfiguration<Purchase>
    {
        public void Configure(EntityTypeBuilder<Purchase> builder)
        {
            builder.ToTable("Purchases");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.CouponCode)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(x => x.PurchaseTotal)
               .HasPrecision(18, 2)
               .IsRequired();
        }
    }
}
