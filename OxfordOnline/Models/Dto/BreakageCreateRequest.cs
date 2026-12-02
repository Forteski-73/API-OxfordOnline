namespace OxfordOnline.Models.Dto
{
    /// <summary>
    /// Corpo do POST v1/Breakage. Usuário, preço, status e datas são definidos pela API;
    /// se o cliente enviar esses campos, eles são ignorados. A validação é feita no serviço (422).
    /// </summary>
    public class BreakageCreateRequest
    {
        // Deve ser 0 (ou omitido): o POST só cria.
        public uint? BreakageId { get; set; }

        public string? StoreId { get; set; }

        public string? ProductId { get; set; }

        public int? Quantity { get; set; }

        /// <summary>Pires do conjunto. Omitido/0 = não é conjunto; se informado, CupQuantity também deve ser &gt; 0.</summary>
        public int? SaucerQuantity { get; set; }

        /// <summary>Xícaras do conjunto. Omitido/0 = não é conjunto; se informado, SaucerQuantity também deve ser &gt; 0.</summary>
        public int? CupQuantity { get; set; }

        public string? Reason { get; set; }

        public string? PhotoUrl { get; set; }
    }
}
