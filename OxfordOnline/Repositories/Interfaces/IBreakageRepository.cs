using Microsoft.EntityFrameworkCore.Query;
using Microsoft.EntityFrameworkCore.Storage;
using OxfordOnline.Models;
using OxfordOnline.Models.Dto;
using OxfordOnline.Models.Enums;
using System.Linq.Expressions;

namespace OxfordOnline.Repositories.Interfaces
{
    public interface IBreakageRepository
    {
        // Consultas (projeção direta para DTO, sem tracking)
        Task<List<BreakageResponse>> SearchAsync(
            IReadOnlyCollection<BreakageStatus>? statuses,
            IReadOnlyCollection<string>? storeIds,
            DateTime? createdFrom,
            DateTime? createdBefore);
        Task<BreakageResponse?> GetResponseByIdAsync(uint breakageId);
        Task<BreakageRecord?> GetSnapshotAsync(uint breakageId);
        Task<List<BreakageHistoryResponse>> GetHistoryAsync(uint breakageId);

        // Apoio a validações e acesso
        Task<bool> ProductExistsAsync(string productId);
        Task<decimal?> GetUnitPriceAsync(string productId, string storeId);
        Task<Store?> GetStoreAsync(string storeId);
        Task<List<StoreResponse>> GetActiveStoresAsync(IReadOnlyCollection<string>? storeIds);
        Task<string?> GetProfileNameAsync(int profileId);
        Task<List<string>> GetUserStoreIdsAsync(int userId);
        Task<CurrentUser?> GetApiUserByLoginAsync(string login);

        // Escrita
        Task<IDbContextTransaction> BeginTransactionAsync();
        Task AddAsync(BreakageRecord breakage);
        Task AddHistoryAsync(IEnumerable<BreakageHistory> history);
        Task<int> UpdateIfAsync(
            uint breakageId,
            Expression<Func<BreakageRecord, bool>> expectedState,
            Expression<Func<SetPropertyCalls<BreakageRecord>, SetPropertyCalls<BreakageRecord>>> setters);
        Task SaveAsync();
        void ClearTracking();
    }
}
