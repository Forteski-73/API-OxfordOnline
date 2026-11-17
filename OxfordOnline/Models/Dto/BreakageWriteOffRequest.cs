namespace OxfordOnline.Models.Dto
{
    /// <summary>Corpo do POST v1/Breakage/writeoff.</summary>
    public class BreakageWriteOffRequest
    {
        public List<uint>? Ids { get; set; }
    }

    public class BreakageWriteOffResult
    {
        public List<uint> Succeeded { get; set; } = new();

        public List<BreakageWriteOffFailure> Failed { get; set; } = new();
    }

    public class BreakageWriteOffFailure
    {
        public uint Id { get; set; }

        public string Message { get; set; } = string.Empty;
    }
}
