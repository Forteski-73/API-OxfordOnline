using Microsoft.EntityFrameworkCore.Query;
using OxfordOnline.Models;
using OxfordOnline.Models.Dto;
using OxfordOnline.Models.Enums;
using OxfordOnline.Repositories.Interfaces;
using OxfordOnline.Resources;
using OxfordOnline.Services.Interfaces;
using System.Globalization;
using System.Linq.Expressions;

namespace OxfordOnline.Services
{
    /// <summary>
    /// Gestão de Quebras v2.1. Cada perfil só age na sua fila; as regras estão em
    /// <see cref="BreakageTransitions"/>. Ordem de validação em toda ação:
    /// 404 (registro) → 403 (perfil) → 403 (loja) → 409 (fila) → 422 (corpo) → update condicional (409).
    /// Toda mudança grava o histórico na mesma transação.
    /// </summary>
    public class BreakageService
    {
        private const int MaxTextLength = 500;
        private const int MaxReasonLength = 200;
        private const string FieldQuantity = "quantity";
        private const string FieldSaucerQuantity = "saucer_quantity";
        private const string FieldCupQuantity = "cup_quantity";
        private const string FieldPhotoUrl = "photo_url";

        /// <summary>Regra do CHECK do banco: ambos 0 (avulso) ou ambos &gt; 0 (conjunto). Retorna o pires validado.</summary>
        private static uint ValidateSetQuantity(int saucer, int cup)
        {
            if (saucer < 0 || cup < 0 || (saucer == 0) != (cup == 0))
                throw BreakageException.Unprocessable(EndPointsMessages.BreakageSetQuantityInvalid);
            return (uint)saucer;
        }

        private const BreakageProfile ListProfiles = BreakageProfile.GerenteLoja | BreakageProfile.ControlesInternos;
        private const BreakageProfile AnyProfile = BreakageProfile.Estoquista | ListProfiles;

        // Sem filtro de status, EXCLUIDO não é listado; só vem quando pedido explicitamente.
        private static readonly BreakageStatus[] _defaultListStatuses =
            Enum.GetValues<BreakageStatus>().Where(s => s != BreakageStatus.EXCLUIDO).ToArray();

        private readonly IBreakageRepository _repository;
        private readonly IBreakageAccessService _access;
        private readonly ILogger<BreakageService> _logger;

        public BreakageService(
            IBreakageRepository repository,
            IBreakageAccessService access,
            ILogger<BreakageService> logger)
        {
            _repository = repository;
            _access = access;
            _logger = logger;
        }

        // ===================== Consultas =====================

        public async Task<List<StoreResponse>> GetStoresAsync()
        {
            await RequireAnyProfileAsync(AnyProfile);
            return await _repository.GetActiveStoresAsync(await _access.GetVisibleStoreIdsAsync());
        }

        public async Task<List<BreakageResponse>> SearchAsync(string? status, string? storeId, string? dateFrom, string? dateTo)
        {
            // ESTOQUISTA não tem listas.
            await RequireAnyProfileAsync(ListProfiles);

            IReadOnlyCollection<BreakageStatus> statuses = ParseStatuses(status) ?? (IReadOnlyCollection<BreakageStatus>)_defaultListStatuses;
            var from = ParseDate(dateFrom, nameof(dateFrom));
            var to = ParseDate(dateTo, nameof(dateTo));

            IReadOnlyCollection<string>? storeIds = await _access.GetVisibleStoreIdsAsync();
            if (!string.IsNullOrWhiteSpace(storeId))
            {
                storeId = storeId.Trim();
                if (storeIds != null && !storeIds.Contains(storeId, StringComparer.OrdinalIgnoreCase))
                    throw BreakageException.Forbidden(EndPointsMessages.BreakageStoreOutOfScope);
                storeIds = new[] { storeId };
            }

            // dateTo é inclusivo: created_at < dateTo + 1 dia.
            return await _repository.SearchAsync(statuses, storeIds, from, to?.AddDays(1));
        }

        public async Task<List<BreakageHistoryResponse>> GetHistoryAsync(uint breakageId)
        {
            var record = await LoadAsync(breakageId);
            var profiles = await RequireAnyProfileAsync(ListProfiles);

            if (!profiles.HasFlag(BreakageProfile.ControlesInternos))
                await RequireStoreAsync(record, BreakageProfile.GerenteLoja);

            return await _repository.GetHistoryAsync(breakageId);
        }

        // ===================== Criação =====================

        public async Task<BreakageResponse> CreateAsync(BreakageCreateRequest request)
        {
            var transition = BreakageTransitions.Create;
            await RequireAnyProfileAsync(transition.Profile);

            if (request.BreakageId is not (null or 0))
                throw BreakageException.BadRequest(EndPointsMessages.BreakageCreateOnly);

            var storeId = RequireText(request.StoreId, "storeId", 10);
            if (!await _access.CanActOnStoreAsync(storeId, transition.Profile))
                throw BreakageException.Forbidden(EndPointsMessages.BreakageStoreOutOfScope);

            var productId = RequireText(request.ProductId, "productId", 10);
            var reason = RequireText(request.Reason, "reason", MaxReasonLength);
            var photoUrl = RequireText(request.PhotoUrl, "photoUrl", MaxTextLength);
            var quantity = request.Quantity ?? 1;
            if (quantity < 1)
                throw BreakageException.Unprocessable(EndPointsMessages.BreakageQuantityInvalid);

            var saucerQuantity = ValidateSetQuantity(request.SaucerQuantity ?? 0, request.CupQuantity ?? 0);
            var cupQuantity = (uint)(request.CupQuantity ?? 0);

            var store = await _repository.GetStoreAsync(storeId);
            if (store == null || !store.Active)
                throw BreakageException.Unprocessable(EndPointsMessages.BreakageStoreInvalid);

            if (!await _repository.ProductExistsAsync(productId))
                throw BreakageException.Unprocessable(EndPointsMessages.ProductNotFound);

            var me = await _access.GetCurrentUserAsync();
            var now = DateTime.Now;

            var record = new BreakageRecord
            {
                StoreId = store.StoreId,
                ProductId = productId,
                Quantity = (uint)quantity,
                SaucerQuantity = saucerQuantity,
                CupQuantity = cupQuantity,
                UnitPrice = await _repository.GetUnitPriceAsync(productId, store.StoreId),
                Reason = reason,
                PhotoUrl = photoUrl,
                Status = transition.To!.Value,
                CreatedBy = me.Login,
                CreatedByUserId = me.Id,
                CreatedAt = now,
            };

            // Registro + evento CRIADO no mesmo SaveChanges (transação implícita).
            record.History.Add(NewHistory(transition.Event, me, now));

            await _repository.AddAsync(record);
            await _repository.SaveAsync();

            return (await _repository.GetResponseByIdAsync(record.BreakageId))!;
        }

        // ===================== Edição =====================

        public async Task<BreakageResponse> EditAsync(uint breakageId, BreakageEditRequest request)
        {
            var transition = BreakageTransitions.Edit;
            var record = await AuthorizeAsync(breakageId, transition);

            var justification = ValidateReason(transition, request.Justification, EndPointsMessages.BreakageJustificationRequired)!;

            var newQuantity = record.Quantity;
            if (request.Quantity.HasValue)
            {
                if (request.Quantity.Value < 1)
                    throw BreakageException.Unprocessable(EndPointsMessages.BreakageQuantityInvalid);
                newQuantity = (uint)request.Quantity.Value;
            }

            var newSaucer = record.SaucerQuantity;
            var newCup = record.CupQuantity;
            if (request.SaucerQuantity.HasValue || request.CupQuantity.HasValue)
            {
                newSaucer = ValidateSetQuantity(request.SaucerQuantity ?? (int)record.SaucerQuantity,
                                                request.CupQuantity ?? (int)record.CupQuantity);
                newCup = (uint)(request.CupQuantity ?? (int)record.CupQuantity);
            }

            var newPhotoUrl = record.PhotoUrl;
            if (request.PhotoUrl != null)
                newPhotoUrl = RequireText(request.PhotoUrl, "photoUrl", MaxTextLength);

            var me = await _access.GetCurrentUserAsync();
            var now = DateTime.Now;
            var history = new List<BreakageHistory>();

            if (newQuantity != record.Quantity)
                history.Add(NewHistory(transition.Event, me, now, justification,
                    FieldQuantity, record.Quantity.ToString(CultureInfo.InvariantCulture), newQuantity.ToString(CultureInfo.InvariantCulture)));

            if (newSaucer != record.SaucerQuantity)
                history.Add(NewHistory(transition.Event, me, now, justification,
                    FieldSaucerQuantity, record.SaucerQuantity.ToString(CultureInfo.InvariantCulture), newSaucer.ToString(CultureInfo.InvariantCulture)));

            if (newCup != record.CupQuantity)
                history.Add(NewHistory(transition.Event, me, now, justification,
                    FieldCupQuantity, record.CupQuantity.ToString(CultureInfo.InvariantCulture), newCup.ToString(CultureInfo.InvariantCulture)));

            if (newPhotoUrl != record.PhotoUrl)
                history.Add(NewHistory(transition.Event, me, now, justification,
                    FieldPhotoUrl, record.PhotoUrl, newPhotoUrl));

            if (history.Count == 0)
                throw BreakageException.Unprocessable(EndPointsMessages.BreakageNothingChanged);

            // Condição inclui os valores lidos: uma edição concorrente também gera 409.
            var oldStatus = record.Status;
            var oldQuantity = record.Quantity;
            var oldSaucer = record.SaucerQuantity;
            var oldCup = record.CupQuantity;
            var oldPhotoUrl = record.PhotoUrl;

            await ApplyCoreAsync(breakageId,
                b => b.Status == oldStatus && b.Quantity == oldQuantity && b.PhotoUrl == oldPhotoUrl
                     && b.SaucerQuantity == oldSaucer && b.CupQuantity == oldCup,
                s => s.SetProperty(b => b.Quantity, newQuantity)
                      .SetProperty(b => b.SaucerQuantity, newSaucer)
                      .SetProperty(b => b.CupQuantity, newCup)
                      .SetProperty(b => b.PhotoUrl, newPhotoUrl),
                history);

            // Recarrega: total_value é recalculado pelo banco.
            return (await _repository.GetResponseByIdAsync(breakageId))!;
        }

        // ===================== Transições =====================

        /// <summary>
        /// Etapa decidida pelo status atual: PENDENTE_GERENTE exige GERENTE_LOJA;
        /// PENDENTE_CI exige CONTROLES_INT. Status fora da fila do usuário → 409.
        /// </summary>
        public async Task<BreakageResponse> ApproveAsync(uint breakageId)
        {
            var record = await LoadAsync(breakageId);
            var profiles = await _access.GetProfilesAsync();

            var mine = BreakageTransitions.Approve.Where(t => profiles.HasFlag(t.Profile)).ToList();
            if (mine.Count == 0)
                throw BreakageException.Forbidden(EndPointsMessages.BreakageForbidden);

            var storeAllowed = false;
            foreach (var t in mine)
                storeAllowed |= await _access.CanActOnStoreAsync(record.StoreId, t.Profile);
            if (!storeAllowed)
                throw BreakageException.Forbidden(EndPointsMessages.BreakageForbidden);

            var transition = mine.FirstOrDefault(t => t.From.Contains(record.Status))
                ?? throw BreakageException.Conflict(EndPointsMessages.BreakageNotInQueue);
            await RequireStoreAsync(record, transition.Profile);

            return await ApplyTransitionAsync(record, transition, null);
        }

        /// <summary>Reprovar (CONTROLES_INT): PENDENTE_CI → DEVOLVIDO. Motivo obrigatório.</summary>
        public async Task<BreakageResponse> ReturnAsync(uint breakageId, BreakageReasonRequest? request) =>
            await TransitionAsync(breakageId, BreakageTransitions.Return, request?.Reason);

        /// <summary>Reenviar ao CI (GERENTE_LOJA): DEVOLVIDO → PENDENTE_CI. Observação opcional.</summary>
        public async Task<BreakageResponse> ResubmitAsync(uint breakageId, BreakageReasonRequest? request) =>
            await TransitionAsync(breakageId, BreakageTransitions.Resubmit, request?.Reason);

        /// <summary>
        /// Exclusão lógica (GERENTE_LOJA): PENDENTE_GERENTE ou DEVOLVIDO → EXCLUIDO. Motivo obrigatório.
        /// O registro e o histórico permanecem no banco.
        /// </summary>
        public async Task<BreakageResponse> DeleteAsync(uint breakageId, BreakageReasonRequest? request) =>
            await TransitionAsync(breakageId, BreakageTransitions.Delete, request?.Reason);

        public async Task<BreakageWriteOffResult> WriteOffAsync(BreakageWriteOffRequest request)
        {
            var transition = BreakageTransitions.WriteOff;
            await RequireAnyProfileAsync(transition.Profile);

            if (request.Ids == null || request.Ids.Count == 0)
                throw BreakageException.Unprocessable(EndPointsMessages.BreakageWriteOffIdsRequired);

            var result = new BreakageWriteOffResult();

            // Cada id é independente: falha em um não desfaz os outros.
            foreach (var id in request.Ids.Distinct())
            {
                try
                {
                    var record = await AuthorizeAsync(id, transition);
                    await ApplyTransitionCoreAsync(record, transition, null);
                    result.Succeeded.Add(id);
                }
                catch (BreakageException ex)
                {
                    result.Failed.Add(new BreakageWriteOffFailure { Id = id, Message = ex.Message });
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, EndPointsMessages.LogErrorWriteOffBreakage, id);
                    result.Failed.Add(new BreakageWriteOffFailure { Id = id, Message = EndPointsMessages.ErrorSave });
                }
            }

            return result;
        }

        // ===================== Motor de transições =====================

        private async Task<BreakageResponse> TransitionAsync(uint breakageId, BreakageTransition transition, string? reason)
        {
            var record = await AuthorizeAsync(breakageId, transition);
            return await ApplyTransitionAsync(record, transition, reason);
        }

        /// <summary>404 → 403 (perfil) → 403 (loja) → 409 (fila).</summary>
        private async Task<BreakageRecord> AuthorizeAsync(uint breakageId, BreakageTransition transition)
        {
            var record = await LoadAsync(breakageId);
            await RequireAnyProfileAsync(transition.Profile);
            await RequireStoreAsync(record, transition.Profile);

            if (!transition.From.Contains(record.Status))
                throw BreakageException.Conflict(EndPointsMessages.BreakageNotInQueue);

            return record;
        }

        private async Task<BreakageResponse> ApplyTransitionAsync(BreakageRecord record, BreakageTransition transition, string? reason)
        {
            await ApplyTransitionCoreAsync(record, transition, reason);
            return (await _repository.GetResponseByIdAsync(record.BreakageId))!;
        }

        // 422 (motivo) → UPDATE ... WHERE status = <status lido> + histórico. O status lido já foi
        // validado contra a fila (AuthorizeAsync), então equivale a "status IN (fila)" e ainda
        // detecta qualquer mudança concorrente.
        private async Task ApplyTransitionCoreAsync(BreakageRecord record, BreakageTransition transition, string? reason)
        {
            var text = ValidateReason(transition, reason, EndPointsMessages.BreakageReasonRequired);
            var me = await _access.GetCurrentUserAsync();
            var now = DateTime.Now;
            var expected = record.Status;

            await ApplyCoreAsync(record.BreakageId,
                b => b.Status == expected,
                BuildSetters(transition, me, now, text),
                new[] { NewHistory(transition.Event, me, now, text) });
        }

        private static Expression<Func<SetPropertyCalls<BreakageRecord>, SetPropertyCalls<BreakageRecord>>> BuildSetters(
            BreakageTransition transition, CurrentUser me, DateTime now, string? reason)
        {
            var to = transition.To!.Value;

            return (transition.Stamp, transition.SetsRejectionReason) switch
            {
                (BreakageStamp.Manager, false) => s => s
                    .SetProperty(b => b.Status, to)
                    .SetProperty(b => b.ManagerReviewedBy, me.Login)
                    .SetProperty(b => b.ManagerReviewedByUserId, me.Id)
                    .SetProperty(b => b.ManagerReviewedAt, now),

                (BreakageStamp.Manager, true) => s => s
                    .SetProperty(b => b.Status, to)
                    .SetProperty(b => b.RejectionReason, reason)
                    .SetProperty(b => b.ManagerReviewedBy, me.Login)
                    .SetProperty(b => b.ManagerReviewedByUserId, me.Id)
                    .SetProperty(b => b.ManagerReviewedAt, now),

                (BreakageStamp.InternalControl, false) => s => s
                    .SetProperty(b => b.Status, to)
                    .SetProperty(b => b.IcReviewedBy, me.Login)
                    .SetProperty(b => b.IcReviewedByUserId, me.Id)
                    .SetProperty(b => b.IcReviewedAt, now),

                (BreakageStamp.InternalControl, true) => s => s
                    .SetProperty(b => b.Status, to)
                    .SetProperty(b => b.RejectionReason, reason)
                    .SetProperty(b => b.IcReviewedBy, me.Login)
                    .SetProperty(b => b.IcReviewedByUserId, me.Id)
                    .SetProperty(b => b.IcReviewedAt, now),

                (BreakageStamp.WrittenOff, false) => s => s
                    .SetProperty(b => b.Status, to)
                    .SetProperty(b => b.WrittenOffBy, me.Login)
                    .SetProperty(b => b.WrittenOffByUserId, me.Id)
                    .SetProperty(b => b.WrittenOffAt, now),

                _ => throw new InvalidOperationException($"Transição sem setters definidos: {transition.Action}."),
            };
        }

        // UPDATE condicional + histórico numa transação explícita. 0 linhas → 409.
        private async Task ApplyCoreAsync(
            uint breakageId,
            Expression<Func<BreakageRecord, bool>> expectedState,
            Expression<Func<SetPropertyCalls<BreakageRecord>, SetPropertyCalls<BreakageRecord>>> setters,
            IEnumerable<BreakageHistory> history)
        {
            await using var transaction = await _repository.BeginTransactionAsync();
            try
            {
                if (await _repository.UpdateIfAsync(breakageId, expectedState, setters) == 0)
                    throw BreakageException.Conflict(EndPointsMessages.BreakageChangedByOther);

                foreach (var h in history)
                    h.BreakageId = breakageId;

                await _repository.AddHistoryAsync(history);
                await _repository.SaveAsync();
                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                // Descarta o histórico pendente no contexto para não ser gravado num próximo SaveChanges
                // (ex.: próximo id do writeoff em lote).
                _repository.ClearTracking();
                throw;
            }
        }

        // ===================== Apoio =====================

        private async Task<BreakageProfile> RequireAnyProfileAsync(BreakageProfile required)
        {
            var profiles = await _access.GetProfilesAsync();
            if ((profiles & required) == 0)
                throw BreakageException.Forbidden(EndPointsMessages.BreakageForbidden);
            return profiles;
        }

        private async Task<BreakageRecord> LoadAsync(uint breakageId) =>
            await _repository.GetSnapshotAsync(breakageId)
                ?? throw BreakageException.NotFound(EndPointsMessages.BreakageNotFound);

        private async Task RequireStoreAsync(BreakageRecord record, BreakageProfile asProfile)
        {
            if (!await _access.CanActOnStoreAsync(record.StoreId, asProfile))
                throw BreakageException.Forbidden(EndPointsMessages.BreakageForbidden);
        }

        /// <summary>Aplica a regra de motivo da transição. Retorna o texto (trim) ou null.</summary>
        private static string? ValidateReason(BreakageTransition transition, string? value, string requiredMessage)
        {
            var text = string.IsNullOrWhiteSpace(value) ? null : value.Trim();

            if (transition.Reason == BreakageReasonRule.Required
                && (text == null || text.Length < BreakageTransitions.MinReasonLength))
                throw BreakageException.Unprocessable(requiredMessage);

            if (transition.Reason == BreakageReasonRule.None)
                return null;

            if (text?.Length > MaxTextLength)
                throw BreakageException.Unprocessable(string.Format(EndPointsMessages.BreakageFieldTooLong, "reason", MaxTextLength));

            return text;
        }

        private static string RequireText(string? value, string field, int maxLength)
        {
            var text = value?.Trim();
            if (string.IsNullOrEmpty(text))
                throw BreakageException.Unprocessable(string.Format(EndPointsMessages.BreakageFieldRequired, field));
            if (text.Length > maxLength)
                throw BreakageException.Unprocessable(string.Format(EndPointsMessages.BreakageFieldTooLong, field, maxLength));
            return text;
        }

        private static List<BreakageStatus>? ParseStatuses(string? status)
        {
            if (string.IsNullOrWhiteSpace(status)) return null;

            var result = new List<BreakageStatus>();
            foreach (var part in status.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                // Só aceita o nome exato (Enum.TryParse aceitaria números).
                if (!Enum.GetNames<BreakageStatus>().Contains(part))
                    throw BreakageException.BadRequest(string.Format(EndPointsMessages.BreakageInvalidStatus, part));
                result.Add(Enum.Parse<BreakageStatus>(part));
            }
            return result;
        }

        private static DateTime? ParseDate(string? value, string field)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;

            if (!DateTime.TryParseExact(value.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                throw BreakageException.BadRequest(string.Format(EndPointsMessages.BreakageInvalidDate, field));
            return date;
        }

        private static BreakageHistory NewHistory(
            BreakageEvent evt, CurrentUser me, DateTime now,
            string? justification = null, string? fieldName = null, string? oldValue = null, string? newValue = null) =>
            new()
            {
                Event = evt,
                FieldName = fieldName,
                OldValue = oldValue,
                NewValue = newValue,
                Justification = justification,
                CreatedBy = me.Login,
                CreatedByUserId = me.Id,
                CreatedAt = now,
            };
    }
}
