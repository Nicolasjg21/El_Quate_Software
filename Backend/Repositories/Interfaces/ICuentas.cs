using ElQuateDePatty.Models;
using ElQuateDePatty.Services;

namespace ElQuateDePatty.Repositories.Interfaces
{
    public interface ICuentasRepository
    {
        /// <summary>Lista las cuentas.</summary>
        Task<List<Cuentas>> GetCuentas(string? estado = null);

        Task<Cuentas?> GetCuentasById(int id);

        Task<bool> PostCuentas(Cuentas cuentas);

        Task<bool> PutCuentas(Cuentas cuentas);

        Task<bool> DeleteCuentas(Cuentas cuentas);

        /// <summary>Cobra la cuenta en una sola transacción.</summary>
        Task<ResultadoCobro> Cobrar(int idCuenta, int idMetodo, decimal? totalEsperado, int idUsuario);
    }
}