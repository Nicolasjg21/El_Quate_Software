using ElQuateDePatty.Models;
using ElQuateDePatty.Services;

namespace ElQuateDePatty.Repositories.Interfaces
{
    public interface ICombosRepository
    {
        /// <summary>Combos con sus grupos, opciones y productos.</summary>
        Task<List<Combos>> Listar(bool soloActivos);

        /// <summary>Combo con sus grupos y opciones, para editarlo (con seguimiento de cambios).</summary>
        Task<Combos?> Obtener(int idCombo);

        /// <summary>Precio de venta de los productos activos indicados.</summary>
        Task<Dictionary<int, decimal>> PreciosProductosActivos(IEnumerable<int> idsProducto);

        /// <summary>true si otro combo ya usa ese nombre (sin distinguir mayúsculas).</summary>
        Task<bool> NombreEnUso(string nombreCombo, int exceptoIdCombo);

        Task<bool> CrearConAuditoria(Combos combo, Auditorias auditoria);

        Task<bool> ActualizarConAuditoria(Combos combo, Auditorias auditoria);

        /// <summary>Reemplaza la composición del combo y guarda nombre, precio y auditoría, en una transacción. combo debe venir de Obtener.</summary>
        Task<bool> ReemplazarComposicionConAuditoria(Combos combo, List<ComboGrupos> nuevosGrupos, Auditorias auditoria);

        /// <summary>Combos vendidos en los pedidos de una cuenta.</summary>
        Task<List<PedidoCombos>> VendidosPorCuenta(int idCuenta);

        /// <summary>Vende un combo en una sola transacción.</summary>
        Task<ResultadoVentaCombo> AgregarCombo(int idPedido, int idCombo, IReadOnlyList<EleccionGrupo> elecciones, int idUsuario);

        /// <summary>Quita un combo vendido y devuelve todos sus componentes al inventario, en una transacción.</summary>
        Task<ResultadoVentaCombo> QuitarCombo(int idPedidoCombo, int idUsuario);
    }
}
