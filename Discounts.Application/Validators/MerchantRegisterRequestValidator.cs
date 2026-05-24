using Discounts.Application.Models.Auth.Register;
using FluentValidation;

namespace Discounts.Application.Validators
{
    public class MerchantRegisterRequestValidator : AbstractValidator<MerchantRegisterModel>
    {
        public MerchantRegisterRequestValidator()
        {
            Include(new UserRegisterRequestValidator());

            RuleFor(x => x.CompanyName)
                .NotEmpty()
                .WithMessage("First name is required")
                .MaximumLength(150)
                .WithMessage("Company Name exceed 150 characters");

            RuleFor(x => x.Description)
                .NotEmpty()
                .WithMessage("Description is required")
                .MaximumLength(300)
                .WithMessage("Description exceed 300 characters");

            RuleFor(x => x.Address)
                .NotEmpty()
                .WithMessage("Address is required")
                .MaximumLength(200)
                .WithMessage("Address exceed 200 characters");

            RuleFor(x => x.LogoUrl)
                .MaximumLength(200)
                .WithMessage("Url exceed 200 characters");

        }
    }
}
