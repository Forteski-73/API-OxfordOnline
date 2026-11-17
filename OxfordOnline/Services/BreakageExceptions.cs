namespace OxfordOnline.Services
{
    /// <summary>
    /// Erros de negócio do módulo de quebras. O controller converte StatusCode + Message em
    /// { message } com o código HTTP correspondente. Tipo próprio para não ser confundido
    /// com as exceções de infraestrutura do EF (essas continuam virando 500).
    /// </summary>
    public class BreakageException : Exception
    {
        public int StatusCode { get; }

        public BreakageException(int statusCode, string message) : base(message)
        {
            StatusCode = statusCode;
        }

        public static BreakageException BadRequest(string message) => new(StatusCodes.Status400BadRequest, message);
        public static BreakageException Unauthorized(string message) => new(StatusCodes.Status401Unauthorized, message);
        public static BreakageException Forbidden(string message) => new(StatusCodes.Status403Forbidden, message);
        public static BreakageException NotFound(string message) => new(StatusCodes.Status404NotFound, message);
        public static BreakageException Conflict(string message) => new(StatusCodes.Status409Conflict, message);
        public static BreakageException Unprocessable(string message) => new(StatusCodes.Status422UnprocessableEntity, message);
    }
}
