namespace OxfordOnline.Models.Dto
{
    /// <summary>Corpo do POST v1/Breakage/{id}/edit. Envie só os campos alterados.</summary>
    public class BreakageEditRequest
    {
        public int? Quantity { get; set; }

        /// <summary>Pires do conjunto (0 = não é conjunto). Deve ser consistente com CupQuantity.</summary>
        public int? SaucerQuantity { get; set; }

        /// <summary>Xícaras do conjunto (0 = não é conjunto). Deve ser consistente com SaucerQuantity.</summary>
        public int? CupQuantity { get; set; }

        public string? PhotoUrl { get; set; }

        // Obrigatória, com no mínimo 10 caracteres.
        public string? Justification { get; set; }
    }
}
