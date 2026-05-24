using Discounts.Application.Models.Offer;
using FluentValidation;

namespace Discounts.Application.Validators
{
    public class UpdateOfferRequestValidator : AbstractValidator<UpdateOfferRequest>
    {
        public UpdateOfferRequestValidator()
        {
            RuleFor(x => x.Title)
                .NotEmpty().WithMessage("Title cannot be empty")
                .MaximumLength(100).WithMessage("Title cannot exceed 100 characters")
                .When(x => x.Title != null);

            RuleFor(x => x.Description)
                .NotEmpty().WithMessage("Description cannot be empty")
                .MinimumLength(20).WithMessage("Description must be at least 20 characters")
                .MaximumLength(300).WithMessage("Description cannot exceed 300 characters")
                .When(x => x.Description != null);

            RuleFor(x => x.ImageUrl)
                .NotEmpty().WithMessage("ImageUrl cannot be empty")
                .MaximumLength(200).WithMessage("ImageUrl cannot exceed 200 characters")
                .When(x => x.ImageUrl != null);

            RuleFor(x => x.OriginalPrice)
                .GreaterThan(0).WithMessage("Original price must be greater than 0")
                .When(x => x.OriginalPrice.HasValue);

            RuleFor(x => x.DiscountedPrice)
                .GreaterThan(0).WithMessage("Discounted price must be greater than 0")
                .When(x => x.DiscountedPrice.HasValue);

            RuleFor(x => x)
                .Must(x => x.DiscountedPrice!.Value < x.OriginalPrice!.Value)
                .WithMessage("Discounted price must be less than original price")
                .When(x => x.DiscountedPrice.HasValue && x.OriginalPrice.HasValue);

            RuleFor(x => x.Quantity)
                .GreaterThan(0).WithMessage("Quantity must be greater than 0")
                .LessThanOrEqualTo(999999).WithMessage("Quantity cannot exceed 999,999")
                .When(x => x.Quantity.HasValue);

            RuleFor(x => x.StartDate)
                .GreaterThanOrEqualTo(DateTime.UtcNow.Date)
                .WithMessage("Start date cannot be in the past")
                .When(x => x.StartDate.HasValue);

            RuleFor(x => x.EndDate)
                .GreaterThanOrEqualTo(DateTime.UtcNow.Date)
                .WithMessage("End date cannot be in the past")
                .When(x => x.EndDate.HasValue);

            RuleFor(x => x.EndDate)
                .GreaterThan(x => x.StartDate!.Value)
                .WithMessage("End date must be after start date")
                .When(x => x.EndDate.HasValue && x.StartDate.HasValue);

            RuleFor(x => x.EndDate)
                .LessThan(x => x.StartDate!.Value.AddMonths(3))
                .WithMessage("Offer duration cannot exceed 3 months")
                .When(x => x.EndDate.HasValue && x.StartDate.HasValue);

            RuleFor(x => x.CategoryIds)
                .NotEmpty().WithMessage("At least one category is required")
                .Must(ids => ids!.All(id => id > 0))
                    .WithMessage("All category IDs must be positive numbers")
                .Must(ids => ids!.Distinct().Count() == ids!.Count)
                    .WithMessage("Duplicate categories are not allowed")
                .When(x => x.CategoryIds != null);
        }
    }
}
