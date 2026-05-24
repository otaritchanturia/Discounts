using System.Text.Json;
using Discounts.Application.Exceptions;
using Discounts.Application.Exceptions.Auth;
using Discounts.Application.Exceptions.Auth.UpdateFailure;
using Discounts.Application.Exceptions.Category;
using Discounts.Application.Exceptions.Offer;
using Discounts.Application.Exceptions.Purchase;
using Discounts.Application.Exceptions.Reservation;
using Discounts.Application.Models.Error;

namespace Discounts.API.Middlewares
{
    public class GlobalExceptionHandlerMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<GlobalExceptionHandlerMiddleware> _logger;

        public GlobalExceptionHandlerMiddleware(RequestDelegate next, ILogger<GlobalExceptionHandlerMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context).ConfigureAwait(false);
            }
            catch(Exception ex)
            {
                await HandleExceptionAsync(context, ex).ConfigureAwait(false);
            }
        }

        private async Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            var errorResponse = CreateErrorResponse(exception);
            var result = JsonSerializer.Serialize(errorResponse);

            context.Response.ContentType = "application/json";
            context.Response.StatusCode = errorResponse.StatusCode;
            _logger.LogError(exception, "Exception caught in middleware: {StatusCode} - {Message}", errorResponse.StatusCode, errorResponse.Message);

            await context.Response.WriteAsync(result).ConfigureAwait(false);
        }

        private static ErrorResponse CreateErrorResponse(Exception exception)
        {
            return exception switch
            {

                PasswordChangeFailureException ex => new ErrorResponse(ex.Message, 400, ex.Code),
                EmailChangeFailureException ex => new ErrorResponse(ex.Message, 400, ex.Code),
                PhoneChangeFailureException ex => new ErrorResponse(ex.Message, 400, ex.Code),
                RegistrationFailureException ex => new ErrorResponse(ex.Message, 400, ex.Code),
                LoginFailureException ex => new ErrorResponse(ex.Message, 400, ex.Code),
                UserBlockFailureException ex => new ErrorResponse(ex.Message, 400, ex.Code),
                InvalidRoleException ex => new ErrorResponse(ex.Message, 400, ex.Code),
                InvalidOfferException ex => new ErrorResponse(ex.Message, 400, ex.Code),
                OfferEditWindowExpiredException ex => new ErrorResponse(ex.Message, 400, ex.Code),
                OfferNotInStateOfReturnException ex => new ErrorResponse(ex.Message, 400, ex.Code),
                OfferNotApprovedException ex => new ErrorResponse(ex.Message, 400, ex.Code),
                ValidationException ex => new ErrorResponse("Validation failed", 400, ex.Code)
                {
                    Details = ex.Errors
                },
                ReservationAccessDeniedException ex => new ErrorResponse(ex.Message, 403, ex.Code),
                OfferAccessDeniedException ex => new ErrorResponse(ex.Message, 403, ex.Code),

                CategoryNotFoundException ex => new ErrorResponse(ex.Message, 404, ex.Code),
                GlobalSettingsNotFoundException ex => new ErrorResponse(ex.Message, 404, ex.Code),
                PurchaseNotFoundException ex => new ErrorResponse(ex.Message, 404, ex.Code),
                OfferNotFoundException ex => new ErrorResponse(ex.Message, 404, ex.Code),
                MerchantNotFoundException ex => new ErrorResponse(ex.Message, 404, ex.Code),
                CustomerNotFoundException ex => new ErrorResponse(ex.Message, 404, ex.Code),
                ReservationNotFoundException ex => new ErrorResponse(ex.Message, 404, ex.Code),
                UserNotFoundException ex => new ErrorResponse(ex.Message, 404, ex.Code),

                UsernameNotUniqueException ex => new ErrorResponse(ex.Message, 409, ex.Code),
                MerchantHasOngoingOfferException ex => new ErrorResponse(ex.Message, 409, ex.Code),
                PhoneNotUniqueException ex => new ErrorResponse(ex.Message, 409, ex.Code),
                CompanyNameNotUniqueException ex => new ErrorResponse(ex.Message, 409, ex.Code),
                IdentifierNotUniqueException ex => new ErrorResponse(ex.Message, 409, ex.Code),
                PurchaseReturnPolicyException ex => new ErrorResponse(ex.Message, 409, ex.Code),
                InsufficientOfferQuantityException ex => new ErrorResponse(ex.Message, 409, ex.Code),
                InsufficientBalanceException ex => new ErrorResponse(ex.Message, 409, ex.Code),
                CategoryNotUniqueException ex => new ErrorResponse(ex.Message, 409, ex.Code),

                _ => new ErrorResponse("An internal server error occurred",
                    500,
                    "INTERNAL_SERVER_ERROR")
            };
        }

    }
}
