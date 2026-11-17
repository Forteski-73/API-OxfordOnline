using OxfordOnline.Models.Dto;
using OxfordOnline.Models.Enums;
using OxfordOnline.Repositories.Interfaces;
using OxfordOnline.Resources;
using OxfordOnline.Services.Interfaces;
using System.Security.Claims;

namespace OxfordOnline.Services
{
    public class BreakageAccessService : IBreakageAccessService
    {
        private readonly IBreakageRepository _repository;
        private readonly IHttpContextAccessor _httpContextAccessor;

        private bool _loaded;
        private BreakageProfile _profiles;
        private HashSet<string>? _userStoreIds;
        private CurrentUser? _currentUser;

        public BreakageAccessService(IBreakageRepository repository, IHttpContextAccessor httpContextAccessor)
        {
            _repository = repository;
            _httpContextAccessor = httpContextAccessor;
        }

        private ClaimsPrincipal? User => _httpContextAccessor.HttpContext?.User;

        public async Task<CurrentUser> GetCurrentUserAsync()
        {
            if (_currentUser != null) return _currentUser;

            var login = User?.FindFirst(ClaimTypes.Name)?.Value;
            if (string.IsNullOrWhiteSpace(login))
                throw BreakageException.Unauthorized(EndPointsMessages.BreakageUserNotIdentified);

            return _currentUser = await _repository.GetApiUserByLoginAsync(login)
                ?? throw BreakageException.Unauthorized(EndPointsMessages.BreakageUserNotFound);
        }

        public async Task<BreakageProfile> GetProfilesAsync()
        {
            await LoadAsync();
            return _profiles;
        }

        public async Task<IReadOnlyCollection<string>?> GetVisibleStoreIdsAsync()
        {
            await LoadAsync();

            if (_profiles.HasFlag(BreakageProfile.ControlesInternos))
                return null;

            return await GetUserStoreIdsAsync();
        }

        public async Task<bool> CanActOnStoreAsync(string storeId, BreakageProfile asProfile)
        {
            await LoadAsync();

            if ((_profiles & asProfile) == 0)
                return false;

            // CONTROLES_INT age em todas as lojas; ESTOQUISTA e GERENTE_LOJA só nas de user_store.
            if (asProfile == BreakageProfile.ControlesInternos)
                return true;

            return (await GetUserStoreIdsAsync()).Contains(storeId);
        }

        // O perfil do usuário é api_user.profile_id, que vai no token como claim "profileId"
        // (definida no login). Aqui só se lê profiles.name desse id.
        private async Task LoadAsync()
        {
            if (_loaded) return;

            // Login por crachá (Sênior) não tem profileId: sem perfil, sem acesso ao módulo.
            var profileClaim = User?.FindFirst("profileId")?.Value;
            if (int.TryParse(profileClaim, out var profileId))
            {
                var name = await _repository.GetProfileNameAsync(profileId);
                if (name != null && BreakageProfileNames.ByName.TryGetValue(name.Trim(), out var profile))
                    _profiles |= profile;
            }

            _loaded = true;
        }

        private async Task<HashSet<string>> GetUserStoreIdsAsync()
        {
            if (_userStoreIds == null)
            {
                var me = await GetCurrentUserAsync();
                _userStoreIds = new HashSet<string>(
                    await _repository.GetUserStoreIdsAsync(me.Id), StringComparer.OrdinalIgnoreCase);
            }

            return _userStoreIds;
        }
    }
}
