using Discounts.Application.Models.Offer;
using FluentValidation;

namespace Discounts.Application.Validators
{
    public class CreateOfferRequestValidator : AbstractValidator<CreateOfferRequest>
    {
        public CreateOfferRequestValidator()
        {
            RuleFor(x => x.Title)
                .NotEmpty()
                .WithMessage("Title is required")
                .MaximumLength(100)
                .WithMessage("Title cannot exceed 100 characters");

            RuleFor(x => x.Description)
                .NotEmpty()
                .WithMessage("Description is required")
                .MinimumLength(20)
                .WithMessage("Description must be at least 20 characters")
                .MaximumLength(300)
                .WithMessage("Description cannot exceed 300 characters");

            RuleFor(x => x.DiscountedPrice)
                .GreaterThan(0)
                .WithMessage("Discounted price must be greater than 0")
                .LessThan(x => x.OriginalPrice)
                .WithMessage("Discounted price must be less than original price");

            RuleFor(x => x.ImageUrl)
                .MaximumLength(200);

            RuleFor(x => x.Quantity)
                .GreaterThan(0)
                .WithMessage("Quantity must be greater than 0")
                .LessThanOrEqualTo(999999)
                .WithMessage("Quantity cannot exceed 999,999");

            RuleFor(x => x.StartDate)
                .NotEmpty()
                .WithMessage("Start date is required")
                .GreaterThanOrEqualTo(DateTime.Today)
                .WithMessage("Start date cannot be in the past");

            RuleFor(x => x.EndDate)
                .NotEmpty()
                .WithMessage("End date is required")
                .GreaterThan(x => x.StartDate)
                .WithMessage("End date must be after start date")
                .LessThan(x => x.StartDate.AddMonths(3))
                .WithMessage("Offer duration cannot exceed 3 months");

            RuleFor(x => x.CategoryIds)
                .NotEmpty()
                .WithMessage("At least one category is required")
                .Must(ids => ids.All(id => id > 0))
                .WithMessage("All category IDs must be positive numbers")
                .Must(ids => ids.Distinct().Count() == ids.Count)
                .WithMessage("Duplicate categories are not allowed");
        }
    }
}
