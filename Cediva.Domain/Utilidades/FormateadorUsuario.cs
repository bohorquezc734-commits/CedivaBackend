using System;

namespace Cediva.Domain.Utilidades
{
    public static class FormateadorUsuario
    {
        private static readonly string[] SeparadoresRol = new[] { " · ", "·", " - " };

        /// <summary>
        /// Limpia el nombre del usuario si viene concatenado con el rol (ej. "Nercy Romero · Supervisor"),
        /// retornando únicamente el nombre limpio ("Nercy Romero") y el rol extraído/determinado sin duplicidad.
        /// </summary>
        public static (string NombreLimpio, string? RolDetectado) LimpiarNombreYRol(string? nombreCompleto, string? rolActual = null)
        {
            if (string.IsNullOrWhiteSpace(nombreCompleto))
                return (string.Empty, NormalizarTexto(rolActual));

            var texto = nombreCompleto.Trim();

            foreach (var separador in SeparadoresRol)
            {
                var indice = texto.IndexOf(separador, StringComparison.Ordinal);
                if (indice > 0)
                {
                    var nombre = texto.Substring(0, indice).Trim();
                    var rolSufijo = texto.Substring(indice + separador.Length).Trim();

                    var rolFinal = !string.IsNullOrWhiteSpace(rolActual)
                        ? NormalizarTexto(rolActual)
                        : NormalizarTexto(rolSufijo);

                    return (nombre, rolFinal);
                }
            }

            return (texto, NormalizarTexto(rolActual));
        }

        private static string? NormalizarTexto(string? valor)
        {
            return string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
        }
    }
}
