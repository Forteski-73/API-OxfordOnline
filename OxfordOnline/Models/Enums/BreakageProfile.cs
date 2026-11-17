namespace OxfordOnline.Models.Enums
{
    /// <summary>
    /// Perfis da Gestão de Quebras, lidos de profiles.name (perfil do usuário em api_user.profile_id).
    /// </summary>
    [Flags]
    public enum BreakageProfile
    {
        None = 0,
        Estoquista = 1,          // ESTOQUISTA: só registra (GERENTE_LOJA também registra)
        GerenteLoja = 2,         // GERENTE_LOJA: fila da etapa 1
        ControlesInternos = 4,   // CONTROLES_INT: fila da etapa 2 e baixa
    }

    /// <summary>Nomes exatos em profiles.name. Único lugar com esses textos.</summary>
    public static class BreakageProfileNames
    {
        public const string Estoquista = "ESTOQUISTA";
        public const string GerenteLoja = "GERENTE_LOJA";
        public const string ControlesInternos = "CONTROLES_INT";

        public static readonly IReadOnlyDictionary<string, BreakageProfile> ByName =
            new Dictionary<string, BreakageProfile>(StringComparer.OrdinalIgnoreCase)
            {
                [Estoquista] = BreakageProfile.Estoquista,
                [GerenteLoja] = BreakageProfile.GerenteLoja,
                [ControlesInternos] = BreakageProfile.ControlesInternos,
            };
    }
}
