using Discounts.Application.Models.Auth.Register;
using Discounts.Application.Models.Customer;
using Discounts.Application.Models.Pagination;
using Discounts.Domain.Enums;

namespace Discounts.Application.Services.Abstractions
{
    public interface ICustomerService
    {
        Task<CustomerDTO> GetCustomerAsync(int id, CancellationToken cancellationToken);
        Task RegisterCustomerAsync(CustomerRegisterModel model, CancellationToken cancellationToken);
        Task DeleteCustomerAsync(int id, CancellationToken cancellationToken);
        Task ChangeAccountStatusCustomerAsync(int id, AccountStatus status, CancellationToken cancellationToken, DateTime? blockUntil = null);
        Task<PaginatedResult<CustomerDTO>> GetCustomersPaginatedAsync(QueryParameters queryParameters, CancellationToken cancellationToken);
        Task<int> CountCustomers(CancellationToken cancellationToken);
        Task UpdateCustomerAsync(int id, UpdateCustomerRequest model, CancellationToken cancellationToken);
    }
}
