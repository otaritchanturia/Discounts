using Discounts.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Discounts.Persistence.Configurations
{
    public class OfferConfiguration : IEntityTypeConfiguration<Offer>
    {
        public void Configure(EntityTypeBuilder<Offer> builder)
        {
            builder.ToTable("Offers");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Title)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(x => x.Description)
                .IsRequired()
                .HasMaxLength(300);

            builder.Property(x => x.ImageUrl)
                .HasMaxLength(200);

            builder.Property(x => x.StartDate)
                .IsRequired();

            builder.Property(x => x.EndDate)
                .IsRequired();

            builder.Property(x => x.CreatedAt)
                .HasDefaultValueSql("GETUTCDATE()");

            builder.Property(x => x.OriginalPrice)
                   .HasPrecision(18, 2)
                   .IsRequired();

            builder.Property(x => x.DiscountedPrice)
                   .HasPrecision(18, 2)
                   .IsRequired();

            builder
                .Property(x => x.Status)
                .HasConversion<string>()
                .IsRequired();

            builder.HasMany(o => o.Categories)
                .WithMany(c => c.Offers)
                .UsingEntity<OfferCategory>();

            builder.HasMany(x => x.Reservations)
                .WithOne(x => x.Offer)
                .HasForeignKey(x => x.OfferId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(x => x.Purchases)
                .WithOne(x => x.Offer)
                .HasForeignKey(x => x.OfferId)
                .OnDelete(DeleteBehavior.Restrict);
            
        }
    }
}
