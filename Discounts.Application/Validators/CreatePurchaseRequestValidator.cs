using Discounts.Application.Models.Purchase;
using FluentValidation;

namespace Discounts.Application.Validators
{
    public class CreatePurchaseRequestValidator : AbstractValidator<CreatePurchaseRequest>
    {
        public CreatePurchaseRequestValidator()
        {
            RuleFor(x => x.OfferId)
                .GreaterThan(0)
                .WithMessage("OfferId must be greater than 0.");

            RuleFor(x => x.Quantity)
                .GreaterThan(0)
                .WithMessage("Quantity must be greater than 0.");
        }
    }
}
