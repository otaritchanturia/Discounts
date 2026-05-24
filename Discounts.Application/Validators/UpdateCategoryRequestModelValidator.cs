using Discounts.Application.Models.Category;
using FluentValidation;

namespace Discounts.Application.Validators
{
    public class UpdateCategoryRequestModelValidator : AbstractValidator<UpdateCategoryRequestModel>
    {
        public UpdateCategoryRequestModelValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty()
                .WithMessage("Name is required")
                .MaximumLength(80)
                .WithMessage("Username cannot exceed 50 characters")
                .When(x => !string.IsNullOrWhiteSpace(x.Name));

            RuleFor(x => x.LogoUrl)
                .MaximumLength(200)
                .WithMessage("Logo url exceeds 200 characters")
                .When(x => !string.IsNullOrWhiteSpace(x.LogoUrl));

            RuleFor(x => x)
            .Must(x =>!string.IsNullOrWhiteSpace(x.Name) || !string.IsNullOrWhiteSpace(x.LogoUrl))
            .WithMessage("At least one field must be provided for update.");
        }
    }
}
