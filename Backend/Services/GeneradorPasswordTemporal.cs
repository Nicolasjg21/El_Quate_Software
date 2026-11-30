using System.Security.Cryptography;

namespace ElQuateDePatty.Services
{
    /// <summary>Contraseñas temporales para el restablecimiento por la administración.</summary>
    public static class GeneradorPasswordTemporal
    {
        public const int longitud = 12;

        public static readonly TimeSpan vigencia = TimeSpan.FromHours(24);

        private const string alfabeto = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789";

        public static string Generar()
        {
            return RandomNumberGenerator.GetString(alfabeto, longitud);
        }
    }
}
