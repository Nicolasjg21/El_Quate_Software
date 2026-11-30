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

    /// <summary>Resultado de CombosRepository.AgregarCombo / QuitarCombo.</summary>
    public sealed record ResultadoVentaCombo(
        EstadoVentaCombo estado,
        string? mensaje = null,
        PedidoCombos? pedidoCombo = null,
        IReadOnlyList<DetallePedidos>? lineas = null,
        IReadOnlyDictionary<int, int>? stock = null,
        decimal totalCuenta = 0m);
}
