using Discounts.Application.Models.Merchant;
using FluentValidation;

namespace Discounts.Application.Validators
{
    public class UpdateMerchantRequestValidator : AbstractValidator<UpdateMerchantRequest>
    {
        public UpdateMerchantRequestValidator()
        {
            RuleFor(x => x.UserName)
                .MinimumLength(6)
                .WithMessage("Username must be at least 6 characters")
                .MaximumLength(50)
                .WithMessage("Username cannot exceed 50 characters")
                .When(x => !string.IsNullOrWhiteSpace(x.UserName));

            RuleFor(x => x.Email)
                .EmailAddress()
                .WithMessage("Invalid email format")
                .When(x => !string.IsNullOrWhiteSpace(x.Email));

            RuleFor(x => x.Password)
                .MinimumLength(6)
                .WithMessage("Password must be at least 6 characters")
                .Matches("[A-Z]")
                .WithMessage("Password must contain at least one uppercase letter")
                .Matches("[a-z]")
                .WithMessage("Password must contain at least one lowercase letter")
                .Matches("[0-9]")
                .WithMessage("Password must contain at least one number")
                .Matches("[^a-zA-Z0-9]")
                .WithMessage("Password must contain at least one special character")
                .When(x => !string.IsNullOrWhiteSpace(x.Password));

            RuleFor(x => x.NewPassword)
                .MinimumLength(6)
                .WithMessage("Password must be at least 6 characters")
                .Matches("[A-Z]")
                .WithMessage("Password must contain at least one uppercase letter")
                .Matches("[a-z]")
                .WithMessage("Password must contain at least one lowercase letter")
                .Matches("[0-9]")
                .WithMessage("Password must contain at least one number")
                .Matches("[^a-zA-Z0-9]")
                .WithMessage("Password must contain at least one special character")
                .When(x => !string.IsNullOrWhiteSpace(x.NewPassword));

            RuleFor(x => x.CompanyName)
                .NotEmpty()
                .WithMessage("Company name is required")
                .MaximumLength(150)
                .WithMessage("Company Name exceed 150 characters")
                .When(x => !string.IsNullOrWhiteSpace(x.CompanyName));

            RuleFor(x => x.Description)
                .NotEmpty()
                .WithMessage("Description is required")
                .MaximumLength(300)
                .WithMessage("Description exceed 300 characters")
                .When(x => !string.IsNullOrWhiteSpace(x.Description));

            RuleFor(x => x.Address)
                .NotEmpty()
                .WithMessage("Address is required")
                .MaximumLength(200)
                .WithMessage("Address exceed 200 characters")
                .When(x => !string.IsNullOrWhiteSpace(x.Address));

            RuleFor(x => x.LogoUrl)
                .MaximumLength(200)
                .WithMessage("Url exceed 200 characters")
                .When(x => !string.IsNullOrWhiteSpace(x.LogoUrl));

            RuleFor(x => x.PhoneNumber)
                .Matches(@"^\+?[0-9]{9,15}$")
                .WithMessage("Invalid phone number format")
                .When(x => !string.IsNullOrWhiteSpace(x.PhoneNumber));

            RuleFor(x => x)
    .Must(x =>
        !string.IsNullOrWhiteSpace(x.UserName) ||
        !string.IsNullOrWhiteSpace(x.Email) ||
        !string.IsNullOrWhiteSpace(x.Password) ||
        !string.IsNullOrWhiteSpace(x.NewPassword) ||
        !string.IsNullOrWhiteSpace(x.CompanyName) ||
        !string.IsNullOrWhiteSpace(x.LogoUrl) ||
        !string.IsNullOrWhiteSpace(x.Address) ||
        !string.IsNullOrWhiteSpace(x.Description) ||
        !string.IsNullOrWhiteSpace(x.PhoneNumber))
    .WithMessage("At least one field must be provided for update.");
        }
    }
}
