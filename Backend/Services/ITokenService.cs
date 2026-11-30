using ElQuateDePatty.Models;

namespace ElQuateDePatty.Services
{
    public interface ITokenService
    {
        TokenResultado GenerarToken(Usuarios usuario);

        /// <summary>Token nuevo para la misma sesión.</summary>
        TokenResultado? RenovarToken(Usuarios usuario, string idSesion, DateTime inicioSesionUtc);
    }
}