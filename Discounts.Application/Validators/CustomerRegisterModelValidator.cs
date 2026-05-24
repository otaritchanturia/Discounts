using Discounts.Application.Models.Auth.Register;
using FluentValidation;

namespace Discounts.Application.Validators
{
    public class CustomerRegisterModelValidator : AbstractValidator<CustomerRegisterModel>
    {
        public CustomerRegisterModelValidator()
        {
            Include(new UserRegisterRequestValidator());

            RuleFor(x => x.FirstName)
                .NotEmpty()
                .WithMessage("First name is required")
                .MaximumLength(100)
                .WithMessage("First name cannot exceed 50 characters");

            RuleFor(x => x.LastName)
                .NotEmpty()
                .WithMessage("Last name is required")
                .MaximumLength(100)
                .WithMessage("Last name cannot exceed 50 characters");

            RuleFor(x => x.Identifier)
                .NotEmpty()
                .WithMessage("Personal ID is required")
                .Length(11)
                .WithMessage("Personal ID must be 11 characters")
                .Matches("^[0-9]*$")
                .WithMessage("Personal ID must contain only numbers");
            RuleFor(x => x.Email)
                .EmailAddress()
                .WithMessage("Invalid email format");
        }
    }
}
