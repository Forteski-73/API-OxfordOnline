using OxfordOnline.Models.Enums;

namespace OxfordOnline.Models.Dto
{
    /// <summary>Registro de quebra devolvido pelos GETs e pelas ações.</summary>
    public class BreakageResponse
    {
        public uint BreakageId { get; set; }
        public string StoreId { get; set; } = string.Empty;
        public string? StoreName { get; set; }
        public string ProductId { get; set; } = string.Empty;
        public string? ProductName { get; set; }
        public uint Quantity { get; set; }
        public uint SaucerQuantity { get; set; }
        public uint CupQuantity { get; set; }
        public decimal? UnitPrice { get; set; }
        public decimal? TotalValue { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string PhotoUrl { get; set; } = string.Empty;
        public BreakageStatus Status { get; set; }
        public string? RejectionReason { get; set; }
        public int EditCount { get; set; }
        public int ReturnCount { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public string? ManagerReviewedBy { get; set; }
        public DateTime? ManagerReviewedAt { get; set; }
        public string? IcReviewedBy { get; set; }
        public DateTime? IcReviewedAt { get; set; }
        public string? WrittenOffBy { get; set; }
        public DateTime? WrittenOffAt { get; set; }
    }

    /// <summary>Linha da linha do tempo de um registro de quebra.</summary>
    public class BreakageHistoryResponse
    {
        public uint HistoryId { get; set; }
        public uint BreakageId { get; set; }
        public BreakageEvent Event { get; set; }
        public string? FieldName { get; set; }
        public string? OldValue { get; set; }
        public string? NewValue { get; set; }
        public string? Justification { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>Loja visível para o usuário (GET v1/Store).</summary>
    public class StoreResponse
    {
        public string StoreId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
    }
}
