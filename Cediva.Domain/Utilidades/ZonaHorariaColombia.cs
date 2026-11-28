using System;
using Cediva.Domain.Constantes;

namespace Cediva.Domain.Utilidades
{
    public static class ZonaHorariaColombia
    {
        public const string IanaId = "America/Bogota";
        public const string WindowsId = "SA Pacific Standard Time";

        private static readonly TimeZoneInfo TimeZoneInfoColombia = InicializarZonaHoraria();

        private static TimeZoneInfo InicializarZonaHoraria()
        {
            // 1. Intentar IANA ID ("America/Bogota" para Linux, macOS y Windows moderno)
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(IanaId);
            }
            catch (TimeZoneNotFoundException) { }
            catch (InvalidTimeZoneException) { }

            // 2. Intentar Windows ID ("SA Pacific Standard Time")
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(WindowsId);
            }
            catch (TimeZoneNotFoundException) { }
            catch (InvalidTimeZoneException) { }

            // 3. Fallback UTC-5 fijo (Colombia no aplica horario de verano / DST)
            return TimeZoneInfo.CreateCustomTimeZone(
                IanaId,
                TimeSpan.FromHours(-5),
                "Hora estándar de Colombia",
                "Hora estándar de Colombia"
            );
        }

        public static DateTime AhoraEnColombia => ConvertirAUsuario(DateTime.UtcNow);

        public static DateTime ConvertirAUsuario(DateTime fechaUtc)
        {
            var utc = fechaUtc.Kind == DateTimeKind.Utc
                ? fechaUtc
                : DateTime.SpecifyKind(fechaUtc, DateTimeKind.Utc);

            return TimeZoneInfo.ConvertTimeFromUtc(utc, TimeZoneInfoColombia);
        }

        public static string ObtenerHoraLocalFormateada(DateTime? fechaUtc = null)
        {
            var local = fechaUtc.HasValue
                ? ConvertirAUsuario(fechaUtc.Value)
                : AhoraEnColombia;

            return local.ToString(FormatosLogistica.HoraEstandar);
        }
    }
}
