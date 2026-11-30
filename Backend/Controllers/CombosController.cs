using ElQuateDePatty.DTOs.Combos;
using ElQuateDePatty.Mappers;
using ElQuateDePatty.Models;
using ElQuateDePatty.Repositories.Interfaces;
using ElQuateDePatty.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ElQuateDePatty.Controllers
{
    /// <summary>
    /// Combos: consulta (todos), administración (combos.gestionar) y venta en las mesas (cualquier rol con sesión,
    /// igual que agregar un producto suelto). Un combo no tiene stock propio: al venderlo se descuentan sus componentes.
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class CombosController : ControllerBase
    {
        private readonly ICombosRepository combosRepository;
        private readonly ILogger<CombosController> logger;

        public CombosController(ICombosRepository combosRepository, ILogger<CombosController> logger)
        {
            this.combosRepository = combosRepository;
            this.logger = logger;
        }

        // ==================== Consulta ====================

        /// <summary>Lista los combos con sus grupos y opciones. soloActivos=true para vender.</summary>
        [HttpGet("GetCombos")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetCombos([FromQuery] bool soloActivos = false)
        {
            try
            {
                var combos = await combosRepository.Listar(soloActivos) ?? new List<Combos>();

                return Ok(new { statusCode = 200, message = "Consulta de combos realizada correctamente.", data = combos.ToRespuestaDTO() });
            }
            catch (Exception ex)
            {
                return Error500(ex);
            }
        }

        [HttpGet("GetComboById/{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetComboById(int id)
        {
            try
            {
                if (id <= 0)
                    return BadRequest(new { statusCode = 400, message = "El identificador debe ser mayor que cero." });

                var combo = await combosRepository.Obtener(id);

                if (combo == null)
                    return NotFound(new { statusCode = 404, message = "El combo solicitado no existe." });

                return Ok(new { statusCode = 200, message = "Combo encontrado correctamente.", data = combo.ToRespuestaDTO() });
            }
            catch (Exception ex)
            {
                return Error500(ex);
            }
        }

        /// <summary>Combos vendidos en una cuenta (para agrupar sus líneas en la mesa y en el comprobante).</summary>
        [HttpGet("GetVendidos/{idCuenta}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetVendidos(int idCuenta)
        {
            try
            {
                if (idCuenta <= 0)
                    return BadRequest(new { statusCode = 400, message = "El identificador debe ser mayor que cero." });

                var vendidos = await combosRepository.VendidosPorCuenta(idCuenta) ?? new List<PedidoCombos>();

                return Ok(new { statusCode = 200, message = "Consulta de combos vendidos realizada correctamente.", data = vendidos.ToRespuestaDTO() });
            }
            catch (Exception ex)
            {
                return Error500(ex);
            }
        }

        // ==================== Administración ====================

        /// <summary>Crea un combo con sus grupos. Su precio no puede superar lo que cuestan sus productos por separado.</summary>
        [HttpPost("PostCombo")]
        [RequierePermiso(PermisosSistema.combosGestionar)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> PostCombo([FromBody] ComboCrearDTO dto)
        {
            try
            {
                var idUsuario = User.ObtenerIdUsuario();
                if (idUsuario == null)
                    return Unauthorized(new { statusCode = 401, message = "No fue posible identificar al usuario autenticado." });

                if (!ModelState.IsValid || dto == null)
                    return BadRequest(new { statusCode = 400, message = "Los datos del combo no son válidos." });

                var combo = dto.ToEntity();
                var precios = await combosRepository.PreciosProductosActivos(
                    combo.grupos.SelectMany(g => g.opciones).Select(o => o.idProducto));

                var error = ReglasCombo.ValidarEstructura(combo, precios);
                if (error != null)
                    return BadRequest(new { statusCode = 400, message = error });

                if (await combosRepository.NombreEnUso(combo.nombreCombo, 0))
                    return Conflict(new { statusCode = 409, message = "Ya existe un combo con ese nombre." });

                var auditoria = Auditoria("INSERT", idUsuario.Value, null, combo.ToAuditoria());
                await combosRepository.CrearConAuditoria(combo, auditoria);

                var creado = await combosRepository.Obtener(combo.idCombo);
                return Ok(new { statusCode = 200, message = "Combo creado correctamente.", data = (creado ?? combo).ToRespuestaDTO() });
            }
            catch (DbUpdateException ex)
            {
                return Conflicto(ex);
            }
            catch (Exception ex)
            {
                return Error500(ex);
            }
        }

        /// <summary>
        /// Cambia nombre y precio; si trae grupos, reemplaza también la composición (grupos, cantidades, mezcla
        /// y opciones). El precio se valida contra los precios actuales de los productos.
        /// </summary>
        [HttpPut("PutCombo")]
        [RequierePermiso(PermisosSistema.combosGestionar)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> PutCombo([FromBody] ComboActualizarDTO dto)
        {
            try
            {
                var idUsuario = User.ObtenerIdUsuario();
                if (idUsuario == null)
                    return Unauthorized(new { statusCode = 401, message = "No fue posible identificar al usuario autenticado." });

                if (!ModelState.IsValid || dto == null)
                    return BadRequest(new { statusCode = 400, message = "Los datos del combo no son válidos." });

                if (dto.precioVenta != Math.Truncate(dto.precioVenta))
                    return BadRequest(new { statusCode = 400, message = "El precio del combo debe ser un número entero de pesos." });

                var combo = await combosRepository.Obtener(dto.idCombo);
                if (combo == null)
                    return NotFound(new { statusCode = 404, message = "El combo que se desea actualizar no existe." });

                var nombre = dto.nombreCombo.Trim();
                if (await combosRepository.NombreEnUso(nombre, combo.idCombo))
                    return Conflict(new { statusCode = 409, message = "Ya existe otro combo con ese nombre." });

                var antes = combo.ToAuditoria();

                if (dto.grupos != null && dto.grupos.Count > 0)
                {
                    // Composición nueva: se valida completa con los precios actuales de productos activos.
                    var propuesto = new ComboCrearDTO { nombreCombo = nombre, precioVenta = dto.precioVenta, grupos = dto.grupos }.ToEntity();
                    propuesto.idCombo = combo.idCombo;
                    propuesto.estado = combo.estado;
                    var precios = await combosRepository.PreciosProductosActivos(
                        propuesto.grupos.SelectMany(g => g.opciones).Select(o => o.idProducto));

                    var errorEstructura = ReglasCombo.ValidarEstructura(propuesto, precios);
                    if (errorEstructura != null)
                        return BadRequest(new { statusCode = 400, message = errorEstructura });

                    combo.nombreCombo = nombre;
                    combo.precioVenta = dto.precioVenta;

                    await combosRepository.ReemplazarComposicionConAuditoria(combo, propuesto.grupos.ToList(),
                        Auditoria("UPDATE", idUsuario.Value, antes, propuesto.ToAuditoria()));

                    var actualizado = await combosRepository.Obtener(combo.idCombo);
                    return Ok(new { statusCode = 200, message = "Combo actualizado correctamente.", data = (actualizado ?? combo).ToRespuestaDTO() });
                }

                combo.nombreCombo = nombre;
                combo.precioVenta = dto.precioVenta;

                var error = ReglasCombo.ValidarPrecio(combo, combo.PreciosOpciones());
                if (error != null)
                    return BadRequest(new { statusCode = 400, message = error });

                await combosRepository.ActualizarConAuditoria(combo, Auditoria("UPDATE", idUsuario.Value, antes, combo.ToAuditoria()));

                return Ok(new { statusCode = 200, message = "Combo actualizado correctamente.", data = combo.ToRespuestaDTO() });
            }
            catch (DbUpdateException ex)
            {
                return Conflicto(ex);
            }
            catch (Exception ex)
            {
                return Error500(ex);
            }
        }

        /// <summary>Activa o desactiva un combo. Un combo con ventas no se borra: se desactiva.</summary>
        [HttpPut("CambiarEstado")]
        [RequierePermiso(PermisosSistema.combosGestionar)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> CambiarEstado([FromBody] ComboEstadoDTO dto)
        {
            try
            {
                var idUsuario = User.ObtenerIdUsuario();
                if (idUsuario == null)
                    return Unauthorized(new { statusCode = 401, message = "No fue posible identificar al usuario autenticado." });

                if (!ModelState.IsValid || dto == null)
                    return BadRequest(new { statusCode = 400, message = "Los datos no son válidos." });

                var combo = await combosRepository.Obtener(dto.idCombo);
                if (combo == null)
                    return NotFound(new { statusCode = 404, message = "El combo no existe." });

                if (dto.estado)
                {
                    // Si bajó el precio de algún producto, el combo podría haber quedado más caro que por separado.
                    var error = ReglasCombo.ValidarPrecio(combo, combo.PreciosOpciones());
                    if (error != null)
                        return BadRequest(new { statusCode = 400, message = error + " Ajuste el precio antes de activarlo." });
                }

                var antes = combo.ToAuditoria();
                combo.estado = dto.estado;
                await combosRepository.ActualizarConAuditoria(combo, Auditoria("UPDATE", idUsuario.Value, antes, combo.ToAuditoria()));

                return Ok(new
                {
                    statusCode = 200,
                    message = dto.estado ? "Combo activado." : "Combo desactivado.",
                    data = combo.ToRespuestaDTO()
                });
            }
            catch (Exception ex)
            {
                return Error500(ex);
            }
        }

        // ==================== Venta en la mesa ====================

        /// <summary>
        /// Vende un combo en el pedido de una mesa, con lo elegido en cada grupo. Una sola transacción:
        /// si falta stock de un componente, no se vende nada (409).
        /// </summary>
        [HttpPost("AgregarCombo")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> AgregarCombo([FromBody] AgregarComboDTO dto)
        {
            try
            {
                var idUsuario = User.ObtenerIdUsuario();
                if (idUsuario == null)
                    return Unauthorized(new { statusCode = 401, message = "No fue posible identificar al usuario autenticado." });

                if (!ModelState.IsValid || dto == null)
                    return BadRequest(new { statusCode = 400, message = "Los datos del combo no son válidos." });

                var resultado = await combosRepository.AgregarCombo(dto.idPedido, dto.idCombo, dto.ToEleccion(), idUsuario.Value);

                return resultado.estado == EstadoVentaCombo.Hecho
                    ? Ok(new { statusCode = 200, message = "Combo agregado a la cuenta.", data = resultado.ToRespuestaDTO() })
                    : RespuestaVenta(resultado);
            }
            catch (Exception ex)
            {
                return Error500(ex);
            }
        }

        /// <summary>Quita un combo vendido y devuelve todos sus componentes al inventario, en una transacción.</summary>
        [HttpPost("QuitarCombo")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> QuitarCombo([FromBody] QuitarComboDTO dto)
        {
            try
            {
                var idUsuario = User.ObtenerIdUsuario();
                if (idUsuario == null)
                    return Unauthorized(new { statusCode = 401, message = "No fue posible identificar al usuario autenticado." });

                if (!ModelState.IsValid || dto == null)
                    return BadRequest(new { statusCode = 400, message = "Los datos no son válidos." });

                var resultado = await combosRepository.QuitarCombo(dto.idPedidoCombo, idUsuario.Value);

                return resultado.estado == EstadoVentaCombo.Hecho
                    ? Ok(new { statusCode = 200, message = "Combo quitado. Sus productos volvieron al inventario.", data = resultado.ToRespuestaDTO() })
                    : RespuestaVenta(resultado);
            }
            catch (Exception ex)
            {
                return Error500(ex);
            }
        }

        // ==================== Apoyo ====================

        /// <summary>Traduce un resultado de venta que no se pudo completar a su código HTTP.</summary>
        private IActionResult RespuestaVenta(ResultadoVentaCombo r)
        {
            var mensaje = r.mensaje ?? "No fue posible completar la operación.";

            switch (r.estado)
            {
                case EstadoVentaCombo.PedidoNoExiste:
                case EstadoVentaCombo.ComboVendidoNoExiste:
                    return NotFound(new { statusCode = 404, message = mensaje });

                case EstadoVentaCombo.EleccionInvalida:
                    return BadRequest(new { statusCode = 400, codigo = "ELECCION_INVALIDA", message = mensaje });

                case EstadoVentaCombo.SinStock:
                    return Conflict(new { statusCode = 409, codigo = "SIN_STOCK", message = mensaje });

                case EstadoVentaCombo.CuentaNoAbierta:
                    return Conflict(new { statusCode = 409, codigo = "CUENTA_NO_ABIERTA", message = mensaje });

                case EstadoVentaCombo.ComboNoDisponible:
                    return Conflict(new { statusCode = 409, codigo = "COMBO_NO_DISPONIBLE", message = mensaje });

                default:
                    logger.LogError("Resultado de venta de combo no contemplado: {Estado}", r.estado);
                    return StatusCode(500, new { statusCode = 500, message = "Ocurrió un error interno en el servidor." });
            }
        }

        private static Auditorias Auditoria(string accion, int idUsuario, string? antes, string? despues)
        {
            return new Auditorias
            {
                tabla = "Combos",
                accion = accion,
                idUsuario = idUsuario,
                fecha = DateTime.Now,
                datosAnteriores = antes,
                datosNuevos = despues
            };
        }

        private IActionResult Conflicto(DbUpdateException ex)
        {
            logger.LogWarning(ex, "Conflicto de integridad en {Metodo} {Ruta}", Request.Method, Request.Path);

            return Conflict(new
            {
                statusCode = 409,
                message = "La operación no pudo completarse porque viola restricciones de integridad (nombre repetido o producto inexistente)."
            });
        }

        private IActionResult Error500(Exception ex)
        {
            logger.LogError(ex, "Error no controlado en {Metodo} {Ruta}", Request.Method, Request.Path);

            return StatusCode(500, new { statusCode = 500, message = "Ocurrió un error interno en el servidor." });
        }
    }
}
