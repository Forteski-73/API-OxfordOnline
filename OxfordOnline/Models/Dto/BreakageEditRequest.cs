namespace OxfordOnline.Models.Dto
{
    /// <summary>Corpo do POST v1/Breakage/{id}/edit. Envie só os campos alterados.</summary>
    public class BreakageEditRequest
    {
        public int? Quantity { get; set; }

        public string? PhotoUrl { get; set; }

        // Obrigatória, com no mínimo 10 caracteres.
        public string? Justification { get; set; }
    }
}
