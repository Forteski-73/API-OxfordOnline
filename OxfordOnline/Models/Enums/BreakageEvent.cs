namespace OxfordOnline.Models.Enums
{
    // Os nomes são gravados como texto na coluna ENUM breakage_history.event: não renomear.
    public enum BreakageEvent
    {
        CRIADO,
        EDITADO,
        APROVADO_GERENTE,
        REJEITADO_GERENTE,  // legado: nenhuma ação gera mais
        APROVADO_CI,
        DEVOLVIDO_CI,
        REENVIADO_CI,
        BAIXADO,
        EXCLUIDO
    }
}
