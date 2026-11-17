namespace OxfordOnline.Models.Enums
{
    // Os nomes são gravados como texto na coluna ENUM breakage_record.status: não renomear.
    public enum BreakageStatus
    {
        PENDENTE_GERENTE,
        PENDENTE_CI,
        DEVOLVIDO,
        APROVADO,
        REJEITADO,          // legado v1/v2: só leitura, nenhuma ação gera mais
        BAIXADO,
        EXCLUIDO
    }
}
