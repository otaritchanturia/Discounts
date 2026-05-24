using Discounts.Application.Models.Reservation;
using FluentValidation;

namespace Discounts.Application.Validators
{
    internal class CreateReservationRequestValidator : AbstractValidator<CreateReservationRequest>
    {
        public CreateReservationRequestValidator()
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
