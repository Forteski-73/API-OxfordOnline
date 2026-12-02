using System;

namespace OxfordOnline.Services
{
    /// <summary>
    /// Data/hora atual no horário de Brasília, independente do fuso do servidor.
    /// </summary>
    public static class BrasiliaTime
    {
        private static readonly TimeZoneInfo Zone = ResolveZone();

        private static TimeZoneInfo ResolveZone()
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById("E. South America Standard Time"); } // Windows
            catch (TimeZoneNotFoundException) { return TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo"); } // Linux
        }

        public static DateTime Now => TimeZoneInfo.ConvertTime(DateTime.UtcNow, Zone);
    }
}
