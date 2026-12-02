using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.EntityFrameworkCore.Storage;
using OxfordOnline.Data;
using OxfordOnline.Models;
using OxfordOnline.Models.Dto;
using OxfordOnline.Models.Enums;
using OxfordOnline.Repositories.Interfaces;
using System.Linq.Expressions;

namespace OxfordOnline.Repositories
{
    public class BreakageRepository : IBreakageRepository
    {
        private readonly AppDbContext _context;

        public BreakageRepository(AppDbContext context)
        {
            _context = context;
        }

        // Projeção única usada por todos os retornos de registro. editCount é uma subquery COUNT,
        // sem carregar o histórico.
        private static readonly Expression<Func<BreakageRecord, BreakageResponse>> ToResponse = b => new BreakageResponse
        {
            BreakageId = b.BreakageId,
            StoreId = b.StoreId,
            StoreName = b.Store!.Name,
            ProductId = b.ProductId,
            ProductName = b.Product!.ProductName,
            Quantity = b.Quantity,
            SaucerQuantity = b.SaucerQuantity,
            CupQuantity = b.CupQuantity,
            UnitPrice = b.UnitPrice,
            TotalValue = b.TotalValue,
            Reason = b.Reason,
            PhotoUrl = b.PhotoUrl,
            Status = b.Status,
            RejectionReason = b.RejectionReason,
            EditCount = b.History.Count(h => h.Event == BreakageEvent.EDITADO),
            ReturnCount = b.History.Count(h => h.Event == BreakageEvent.DEVOLVIDO_CI),
            CreatedBy = b.CreatedBy,
            CreatedAt = b.CreatedAt,
            ManagerReviewedBy = b.ManagerReviewedBy,
            ManagerReviewedAt = b.ManagerReviewedAt,
            IcReviewedBy = b.IcReviewedBy,
            IcReviewedAt = b.IcReviewedAt,
            WrittenOffBy = b.WrittenOffBy,
            WrittenOffAt = b.WrittenOffAt,
        };

        public async Task<List<BreakageResponse>> SearchAsync(
            IReadOnlyCollection<BreakageStatus>? statuses,
            IReadOnlyCollection<string>? storeIds,
            DateTime? createdFrom,
            DateTime? createdBefore)
        {
            var query = _context.BreakageRecord.AsNoTracking();

            if (statuses != null)
                query = query.Where(b => statuses.Contains(b.Status));

            if (storeIds != null)
                query = query.Where(b => storeIds.Contains(b.StoreId));

            if (createdFrom.HasValue)
                query = query.Where(b => b.CreatedAt >= createdFrom.Value);

            if (createdBefore.HasValue)
                query = query.Where(b => b.CreatedAt < createdBefore.Value);

            return await query
                .OrderByDescending(b => b.CreatedAt)
                .Select(ToResponse)
                .ToListAsync();
        }

        public async Task<BreakageResponse?> GetResponseByIdAsync(uint breakageId) =>
            await _context.BreakageRecord
                .AsNoTracking()
                .Where(b => b.BreakageId == breakageId)
                .Select(ToResponse)
                .FirstOrDefaultAsync();

        // Estado atual sem tracking, usado para validar antes do update condicional.
        public async Task<BreakageRecord?> GetSnapshotAsync(uint breakageId) =>
            await _context.BreakageRecord
                .AsNoTracking()
                .FirstOrDefaultAsync(b => b.BreakageId == breakageId);

        public async Task<List<BreakageHistoryResponse>> GetHistoryAsync(uint breakageId) =>
            await _context.BreakageHistory
                .AsNoTracking()
                .Where(h => h.BreakageId == breakageId)
                // Cronológica (mais antigo primeiro): o app agrupa a linha do tempo por ciclo.
                .OrderBy(h => h.CreatedAt)
                .ThenBy(h => h.HistoryId)
                .Select(h => new BreakageHistoryResponse
                {
                    HistoryId = h.HistoryId,
                    BreakageId = h.BreakageId,
                    Event = h.Event,
                    FieldName = h.FieldName,
                    OldValue = h.OldValue,
                    NewValue = h.NewValue,
                    Justification = h.Justification,
                    CreatedBy = h.CreatedBy,
                    CreatedAt = h.CreatedAt,
                })
                .ToListAsync();

        public async Task<bool> ProductExistsAsync(string productId) =>
            await _context.Product.AnyAsync(p => p.ProductId == productId);

        /// <summary>
        /// Preço em product_invent_dim: prefere a linha do local da loja (location_id = store_id);
        /// sem ela, usa a primeira linha do produto com preço. Null se o produto não tiver preço.
        /// </summary>
        public async Task<decimal?> GetUnitPriceAsync(string productId, string storeId) =>
            await _context.InventDim.AsNoTracking()
                .Where(d => d.ProductId == productId && d.Price != null)
                .OrderBy(d => d.LocationId == storeId ? 0 : 1)
                .ThenBy(d => d.Id)
                .Select(d => d.Price)
                .FirstOrDefaultAsync();

        public async Task<Store?> GetStoreAsync(string storeId) =>
            await _context.Store.AsNoTracking().FirstOrDefaultAsync(s => s.StoreId == storeId);

        public async Task<List<StoreResponse>> GetActiveStoresAsync(IReadOnlyCollection<string>? storeIds)
        {
            var query = _context.Store.AsNoTracking().Where(s => s.Active);

            if (storeIds != null)
                query = query.Where(s => storeIds.Contains(s.StoreId));

            return await query
                .OrderBy(s => s.StoreId)
                .Select(s => new StoreResponse { StoreId = s.StoreId, Name = s.Name })
                .ToListAsync();
        }

        public async Task<string?> GetProfileNameAsync(int profileId) =>
            await _context.Profile
                .AsNoTracking()
                .Where(p => p.Id == profileId)
                .Select(p => p.Name)
                .FirstOrDefaultAsync();

        public async Task<List<string>> GetUserStoreIdsAsync(int userId) =>
            await _context.UserStore
                .AsNoTracking()
                .Where(us => us.UserId == userId)
                .Select(us => us.StoreId)
                .ToListAsync();

        public async Task<CurrentUser?> GetApiUserByLoginAsync(string login) =>
            await _context.ApiUser
                .AsNoTracking()
                .Where(u => u.User == login)
                .Select(u => new CurrentUser(u.Id, u.User))
                .FirstOrDefaultAsync();

        public async Task<IDbContextTransaction> BeginTransactionAsync() =>
            await _context.Database.BeginTransactionAsync();

        public async Task AddAsync(BreakageRecord breakage) =>
            await _context.BreakageRecord.AddAsync(breakage);

        public async Task AddHistoryAsync(IEnumerable<BreakageHistory> history) =>
            await _context.BreakageHistory.AddRangeAsync(history);

        // UPDATE ... WHERE breakage_id = @id AND <estado esperado>. Retorna 0 quando outro usuário
        // alterou o registro entre a leitura e a escrita.
        public async Task<int> UpdateIfAsync(
            uint breakageId,
            Expression<Func<BreakageRecord, bool>> expectedState,
            Expression<Func<SetPropertyCalls<BreakageRecord>, SetPropertyCalls<BreakageRecord>>> setters) =>
            await _context.BreakageRecord
                .Where(b => b.BreakageId == breakageId)
                .Where(expectedState)
                .ExecuteUpdateAsync(setters);

        public async Task SaveAsync() =>
            await _context.SaveChangesAsync();

        public void ClearTracking() =>
            _context.ChangeTracker.Clear();
    }
}
