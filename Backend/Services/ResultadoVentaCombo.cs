using ElQuateDePatty.Models;

namespace ElQuateDePatty.Services
{
    /// <summary>Cómo terminó agregar o quitar un combo de una mesa.</summary>
    public enum EstadoVentaCombo
    {
        Hecho,
        PedidoNoExiste,
        ComboVendidoNoExiste,
        CuentaNoAbierta,
        ComboNoDisponible,
        EleccionInvalida,
        SinStock
    }

    /// <summary>
    /// Resultado de CombosRepository.AgregarCombo / QuitarCombo.
    /// <para>stock: stock resultante de cada producto movido.</para>
    /// <para>totalCuenta: total de la cuenta después del cambio (suma de todas sus líneas).</para>
    /// </summary>
    public sealed record ResultadoVentaCombo(
        EstadoVentaCombo estado,
        string? mensaje = null,
        PedidoCombos? pedidoCombo = null,
        IReadOnlyList<DetallePedidos>? lineas = null,
        IReadOnlyDictionary<int, int>? stock = null,
        decimal totalCuenta = 0m);
}
