namespace OxfordOnline.Models.Enums
{
    public enum BreakageAction
    {
        Create,
        Edit,
        ApproveManager,
        Delete,
        Resubmit,
        ApproveInternalControl,
        Return,
        WriteOff,
    }

    /// <summary>Quais campos de auditoria a ação grava em breakage_record.</summary>
    public enum BreakageStamp
    {
        None,
        Manager,          // manager_reviewed_by / _user_id / _at
        InternalControl,  // ic_reviewed_by / _user_id / _at
        WrittenOff,       // written_off_by / _user_id / _at
    }

    public enum BreakageReasonRule
    {
        None,
        Optional,
        Required,         // obrigatório, mínimo de BreakageTransitions.MinReasonLength caracteres
    }

    /// <summary>
    /// Uma linha da tabela de transições. From = fila do perfil (status aceitos);
    /// To = null quando a ação não muda o status (edição).
    /// </summary>
    public sealed record BreakageTransition(
        BreakageAction Action,
        BreakageProfile Profile,
        BreakageStatus[] From,
        BreakageStatus? To,
        BreakageEvent Event,
        BreakageReasonRule Reason,
        BreakageStamp Stamp,
        bool SetsRejectionReason);

    /// <summary>
    /// Regra central da v2.1: cada perfil só age na sua fila. Toda ação do BreakageService
    /// consulta esta tabela; status fora de From gera 409.
    /// </summary>
    public static class BreakageTransitions
    {
        public const int MinReasonLength = 10;

        public static readonly BreakageTransition Create = new(
            BreakageAction.Create, BreakageProfile.Estoquista | BreakageProfile.GerenteLoja,
            Array.Empty<BreakageStatus>(), BreakageStatus.PENDENTE_GERENTE,
            BreakageEvent.CRIADO, BreakageReasonRule.None, BreakageStamp.None, false);

        public static readonly BreakageTransition Edit = new(
            BreakageAction.Edit, BreakageProfile.GerenteLoja,
            new[] { BreakageStatus.PENDENTE_GERENTE, BreakageStatus.DEVOLVIDO }, null,
            BreakageEvent.EDITADO, BreakageReasonRule.Required, BreakageStamp.None, false);

        public static readonly BreakageTransition ApproveManager = new(
            BreakageAction.ApproveManager, BreakageProfile.GerenteLoja,
            new[] { BreakageStatus.PENDENTE_GERENTE }, BreakageStatus.PENDENTE_CI,
            BreakageEvent.APROVADO_GERENTE, BreakageReasonRule.None, BreakageStamp.Manager, false);

        public static readonly BreakageTransition Delete = new(
            BreakageAction.Delete, BreakageProfile.GerenteLoja,
            new[] { BreakageStatus.PENDENTE_GERENTE, BreakageStatus.DEVOLVIDO }, BreakageStatus.EXCLUIDO,
            BreakageEvent.EXCLUIDO, BreakageReasonRule.Required, BreakageStamp.Manager, true);

        public static readonly BreakageTransition Resubmit = new(
            BreakageAction.Resubmit, BreakageProfile.GerenteLoja,
            new[] { BreakageStatus.DEVOLVIDO }, BreakageStatus.PENDENTE_CI,
            BreakageEvent.REENVIADO_CI, BreakageReasonRule.Optional, BreakageStamp.Manager, false);

        public static readonly BreakageTransition ApproveInternalControl = new(
            BreakageAction.ApproveInternalControl, BreakageProfile.ControlesInternos,
            new[] { BreakageStatus.PENDENTE_CI }, BreakageStatus.APROVADO,
            BreakageEvent.APROVADO_CI, BreakageReasonRule.None, BreakageStamp.InternalControl, false);

        public static readonly BreakageTransition Return = new(
            BreakageAction.Return, BreakageProfile.ControlesInternos,
            new[] { BreakageStatus.PENDENTE_CI }, BreakageStatus.DEVOLVIDO,
            BreakageEvent.DEVOLVIDO_CI, BreakageReasonRule.Required, BreakageStamp.InternalControl, true);

        public static readonly BreakageTransition WriteOff = new(
            BreakageAction.WriteOff, BreakageProfile.ControlesInternos,
            new[] { BreakageStatus.APROVADO }, BreakageStatus.BAIXADO,
            BreakageEvent.BAIXADO, BreakageReasonRule.None, BreakageStamp.WrittenOff, false);

        /// <summary>Approve: a etapa é decidida pelo status atual.</summary>
        public static readonly BreakageTransition[] Approve = { ApproveManager, ApproveInternalControl };
    }
}
