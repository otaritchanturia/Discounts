using Discounts.Application.Models.Auth.Register;
using Discounts.Application.Models.Merchant;
using Discounts.Application.Models.Pagination;
using Discounts.Domain.Enums;

namespace Discounts.Application.Services.Abstractions
{
    public interface IMerchantService
    {
        Task<IEnumerable<MerchantDTO>> GetMerchantsAsync(CancellationToken cancellationToken);
        Task<MerchantDTO> GetMerchantAsync(int id, CancellationToken cancellationToken);
        Task DeleteMerchantAsync(int id, CancellationToken cancellationToken);
        Task RegisterMerchantAsync(MerchantRegisterModel model, CancellationToken cancellationToken);
        Task<int> CountMerchants(CancellationToken cancellationToken);
        Task<PaginatedResult<MerchantDTO>> GetMerchantsPaginatedAsync(QueryParameters queryParameters, CancellationToken cancellationToken);
        Task UpdateMerchantAsync(int id, UpdateMerchantRequest model, CancellationToken cancellationToken);
        Task ChangeAccountStatusCustomerAsync(int id, AccountStatus status, CancellationToken cancellationToken, DateTime? blockUntil = null);

    }
}
