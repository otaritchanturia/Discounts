using Discounts.Application.Models.Customer;
using FluentValidation;

namespace Discounts.Application.Validators
{
    public class UpdateCustomerRequestValidator : AbstractValidator<UpdateCustomerRequest>
    {
        public UpdateCustomerRequestValidator()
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
                .Equal(x => x.Password)
                .WithMessage("New password must match password")
                .When(x => !string.IsNullOrWhiteSpace(x.Password));

            RuleFor(x => x.FirstName)
                .MaximumLength(100)
                .WithMessage("First name cannot exceed 100 characters")
                .When(x => !string.IsNullOrWhiteSpace(x.FirstName));

            RuleFor(x => x.LastName)
                .MaximumLength(100)
                .WithMessage("Last name cannot exceed 100 characters")
                .When(x => !string.IsNullOrWhiteSpace(x.LastName));

            RuleFor(x => x.Identifier)
                .Length(11)
                .WithMessage("Personal ID must be 11 characters")
                .Matches("^[0-9]*$")
                .WithMessage("Personal ID must contain only numbers")
                .When(x => !string.IsNullOrWhiteSpace(x.Identifier));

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
        !string.IsNullOrWhiteSpace(x.FirstName) ||
        !string.IsNullOrWhiteSpace(x.LastName) ||
        !string.IsNullOrWhiteSpace(x.Identifier) ||
        !string.IsNullOrWhiteSpace(x.PhoneNumber))
    .WithMessage("At least one field must be provided for update.");
        }
    }
}
