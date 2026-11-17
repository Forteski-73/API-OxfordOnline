using OxfordOnline.Models.Dto;
using OxfordOnline.Models.Enums;

namespace OxfordOnline.Services.Interfaces
{
    /// <summary>
    /// Perfis e lojas do usuário autenticado no módulo de quebras. Escopo por requisição:
    /// as consultas ao banco são feitas uma vez e reaproveitadas.
    /// </summary>
    public interface IBreakageAccessService
    {
        /// <summary>
        /// Usuário do token (ClaimTypes.Name) resolvido em api_user: id + login.
        /// Lança 401 se o token não tiver usuário ou ele não existir em api_user.
        /// </summary>
        Task<CurrentUser> GetCurrentUserAsync();

        /// <summary>Perfis de quebra do usuário (somados a partir dos menus do seu perfil).</summary>
        Task<BreakageProfile> GetProfilesAsync();

        /// <summary>Lojas que o usuário enxerga. null = todas.</summary>
        Task<IReadOnlyCollection<string>?> GetVisibleStoreIdsAsync();

        /// <summary>
        /// Se o usuário pode agir na loja com o perfil informado: CONTROLES_INT age em todas;
        /// ESTOQUISTA e GERENTE_LOJA só nas lojas de user_store.
        /// </summary>
        Task<bool> CanActOnStoreAsync(string storeId, BreakageProfile asProfile);
    }
}
