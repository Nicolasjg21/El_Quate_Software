using Backend.Tests.Ayudas;
using ElQuateDePatty.Controllers;
using ElQuateDePatty.DTOs.Combos;
using ElQuateDePatty.Models;
using ElQuateDePatty.Repositories.Interfaces;
using ElQuateDePatty.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace Backend.Tests.Controllers;

/// <summary>CombosController: cada resultado se traduce a su código HTTP y el usuario sale del token.</summary>
public class CombosControllerTests
{
    private readonly Mock<ICombosRepository> repoMock = new();

    private CombosController Sut(int? idUsuario = 2) =>
        new(repoMock.Object, NullLogger<CombosController>.Instance) { ControllerContext = Respuestas.ContextoConUsuario(idUsuario) };

    /// <summary>6 Poker ($5.000 c/u) + Todo Rico ($4.000) = $34.000 por separado.</summary>
    private static Combos Combo(decimal precio = 32000m, bool activo = true) => new()
    {
        idCombo = 7, nombreCombo = "6 Poker + Todo Rico", precioVenta = precio, estado = activo,
        grupos = new List<ComboGrupos>
        {
            new() { idGrupo = 1, nombreGrupo = "Cervezas", cantidad = 6, orden = 1, opciones = new List<ComboOpciones>
                { new() { idGrupo = 1, idProducto = 1, producto = new Productos { idProducto = 1, nombreProducto = "Poker", precioVenta = 5000m, estado = true } } } },
            new() { idGrupo = 2, nombreGrupo = "Pasabocas", cantidad = 1, orden = 2, opciones = new List<ComboOpciones>
                { new() { idGrupo = 2, idProducto = 2, producto = new Productos { idProducto = 2, nombreProducto = "Todo Rico", precioVenta = 4000m, estado = true } } } }
        }
    };

    private static ComboCrearDTO Alta(decimal precio = 32000m) => new()
    {
        nombreCombo = "6 Poker + Todo Rico",
        precioVenta = precio,
        grupos = new List<ComboGrupoCrearDTO>
        {
            new() { nombreGrupo = "Cervezas", cantidad = 6, opciones = new List<int> { 1 } },
            new() { nombreGrupo = "Pasabocas", cantidad = 1, opciones = new List<int> { 2 } }
        }
    };

    private static readonly AgregarComboDTO venta = new()
    {
        idPedido = 1, idCombo = 7,
        elecciones = new List<EleccionGrupoDTO>
        {
            new() { idGrupo = 1, items = new List<EleccionItemDTO> { new() { idProducto = 1, cantidad = 6 } } },
            new() { idGrupo = 2, items = new List<EleccionItemDTO> { new() { idProducto = 2, cantidad = 1 } } }
        }
    };

    private void PreciosActivos() =>
        repoMock.Setup(r => r.PreciosProductosActivos(It.IsAny<IEnumerable<int>>()))
            .ReturnsAsync(new Dictionary<int, decimal> { [1] = 5000m, [2] = 4000m });

    // ---------- Consulta ----------

    [Fact]
    public async Task GetCombos_Retorna200ConElPrecioPorSeparado()
    {
        repoMock.Setup(r => r.Listar(true)).ReturnsAsync(new List<Combos> { Combo() });

        var r = await Sut().GetCombos(soloActivos: true);

        r.Should().BeOfType<OkObjectResult>();
        var data = Respuestas.Leer(r, "data").Should().BeAssignableTo<List<ComboRespuestaDTO>>().Subject;
        data.Single().precioSuelto.Should().Be(34000m);
        data.Single().grupos.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetCombos_SinCombos_Retorna200ConListaVacia()
    {
        repoMock.Setup(r => r.Listar(false)).ReturnsAsync(new List<Combos>());

        (await Sut().GetCombos()).Should().BeOfType<OkObjectResult>();
    }

    [Fact]
    public async Task GetVendidos_IdInvalido_Retorna400()
    {
        (await Sut().GetVendidos(0)).Should().BeOfType<BadRequestObjectResult>();
    }

    // ---------- Administración ----------

    [Fact]
    public async Task PostCombo_Valido_LoCreaConAuditoria()
    {
        PreciosActivos();
        repoMock.Setup(r => r.NombreEnUso(It.IsAny<string>(), 0)).ReturnsAsync(false);
        repoMock.Setup(r => r.CrearConAuditoria(It.IsAny<Combos>(), It.IsAny<Auditorias>())).ReturnsAsync(true);

        var r = await Sut().PostCombo(Alta());

        r.Should().BeOfType<OkObjectResult>();
        repoMock.Verify(x => x.CrearConAuditoria(
            It.Is<Combos>(c => c.grupos.Count == 2 && c.precioVenta == 32000m),
            It.Is<Auditorias>(a => a.tabla == "Combos" && a.accion == "INSERT" && a.idUsuario == 2)), Times.Once);
    }

    [Fact]
    public async Task PostCombo_MasCaroQuePorSeparado_Retorna400SinCrear()
    {
        PreciosActivos();

        var r = await Sut().PostCombo(Alta(35000m));

        r.Should().BeOfType<BadRequestObjectResult>();
        repoMock.Verify(x => x.CrearConAuditoria(It.IsAny<Combos>(), It.IsAny<Auditorias>()), Times.Never);
    }

    [Fact]
    public async Task PostCombo_NombreRepetido_Retorna409()
    {
        PreciosActivos();
        repoMock.Setup(r => r.NombreEnUso(It.IsAny<string>(), 0)).ReturnsAsync(true);

        (await Sut().PostCombo(Alta())).Should().BeOfType<ConflictObjectResult>();
    }

    [Fact]
    public async Task PostCombo_SinUsuario_Retorna401()
    {
        (await Sut(idUsuario: null).PostCombo(Alta())).Should().BeOfType<UnauthorizedObjectResult>();
    }

    [Fact]
    public async Task PutCombo_PrecioValido_Actualiza()
    {
        repoMock.Setup(r => r.Obtener(7)).ReturnsAsync(Combo());
        repoMock.Setup(r => r.NombreEnUso(It.IsAny<string>(), 7)).ReturnsAsync(false);

        var r = await Sut().PutCombo(new ComboActualizarDTO { idCombo = 7, nombreCombo = "Promo Poker", precioVenta = 30000m });

        r.Should().BeOfType<OkObjectResult>();
        repoMock.Verify(x => x.ActualizarConAuditoria(
            It.Is<Combos>(c => c.nombreCombo == "Promo Poker" && c.precioVenta == 30000m),
            It.Is<Auditorias>(a => a.accion == "UPDATE")), Times.Once);
    }

    [Fact]
    public async Task PutCombo_MasCaroQuePorSeparado_Retorna400SinGuardar()
    {
        repoMock.Setup(r => r.Obtener(7)).ReturnsAsync(Combo());
        repoMock.Setup(r => r.NombreEnUso(It.IsAny<string>(), 7)).ReturnsAsync(false);

        var r = await Sut().PutCombo(new ComboActualizarDTO { idCombo = 7, nombreCombo = "6 Poker + Todo Rico", precioVenta = 34001m });

        r.Should().BeOfType<BadRequestObjectResult>();
        repoMock.Verify(x => x.ActualizarConAuditoria(It.IsAny<Combos>(), It.IsAny<Auditorias>()), Times.Never);
    }

    [Fact]
    public async Task PutCombo_PrecioConDecimales_Retorna400()
    {
        (await Sut().PutCombo(new ComboActualizarDTO { idCombo = 7, nombreCombo = "X", precioVenta = 30000.5m }))
            .Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task PutCombo_NoExiste_Retorna404()
    {
        repoMock.Setup(r => r.Obtener(7)).ReturnsAsync((Combos?)null);

        (await Sut().PutCombo(new ComboActualizarDTO { idCombo = 7, nombreCombo = "X", precioVenta = 30000m }))
            .Should().BeOfType<NotFoundObjectResult>();
    }

    [Fact]
    public async Task CambiarEstado_Desactivar_Guarda()
    {
        repoMock.Setup(r => r.Obtener(7)).ReturnsAsync(Combo());

        var r = await Sut().CambiarEstado(new ComboEstadoDTO { idCombo = 7, estado = false });

        r.Should().BeOfType<OkObjectResult>();
        repoMock.Verify(x => x.ActualizarConAuditoria(It.Is<Combos>(c => !c.estado), It.IsAny<Auditorias>()), Times.Once);
    }

    [Fact]
    public async Task CambiarEstado_ActivarUnComboQueQuedoMasCaro_Retorna400()
    {
        repoMock.Setup(r => r.Obtener(7)).ReturnsAsync(Combo(precio: 40000m, activo: false));

        (await Sut().CambiarEstado(new ComboEstadoDTO { idCombo = 7, estado = true })).Should().BeOfType<BadRequestObjectResult>();
        repoMock.Verify(x => x.ActualizarConAuditoria(It.IsAny<Combos>(), It.IsAny<Auditorias>()), Times.Never);
    }

    // ---------- Venta ----------

    [Fact]
    public async Task AgregarCombo_Hecho_Retorna200YUsaElUsuarioDelToken()
    {
        var pc = new PedidoCombos { idPedidoCombo = 3, idPedido = 1, idCombo = 7, nombreCombo = "6 Poker + Todo Rico", precioCombo = 32000m };
        repoMock.Setup(r => r.AgregarCombo(1, 7, It.IsAny<IReadOnlyList<EleccionGrupo>>(), 15))
            .ReturnsAsync(new ResultadoVentaCombo(EstadoVentaCombo.Hecho, null, pc,
                new List<DetallePedidos> { new() { idDetalle = 9, idPedido = 1, idProducto = 1, cantidad = 6, precioUnitario = 4706m, idPedidoCombo = 3 },
                                           new() { idDetalle = 10, idPedido = 1, idProducto = 2, cantidad = 1, precioUnitario = 3764m, idPedidoCombo = 3 } },
                new Dictionary<int, int> { [1] = 138, [2] = 35 }, 32000m));

        var r = await Sut(idUsuario: 15).AgregarCombo(venta);

        r.Should().BeOfType<OkObjectResult>();
        var data = Respuestas.Leer(r, "data").Should().BeOfType<VentaComboRespuestaDTO>().Subject;
        data.combo!.idPedidoCombo.Should().Be(3);
        data.lineas.Should().HaveCount(2).And.OnlyContain(l => l.idPedidoCombo == 3);
        data.stock.Should().HaveCount(2);
        data.totalCuenta.Should().Be(32000m);
    }

    [Fact]
    public async Task AgregarCombo_EnviaLaEleccionAlRepositorio()
    {
        repoMock.Setup(r => r.AgregarCombo(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<IReadOnlyList<EleccionGrupo>>(), It.IsAny<int>()))
            .ReturnsAsync(new ResultadoVentaCombo(EstadoVentaCombo.Hecho, null, new PedidoCombos()));

        await Sut().AgregarCombo(venta);

        repoMock.Verify(x => x.AgregarCombo(1, 7, It.Is<IReadOnlyList<EleccionGrupo>>(e =>
            e.Count == 2 && e[0].idGrupo == 1 && e[0].items[0].idProducto == 1 && e[0].items[0].cantidad == 6), 2), Times.Once);
    }

    [Theory]
    [InlineData(EstadoVentaCombo.SinStock, typeof(ConflictObjectResult))]
    [InlineData(EstadoVentaCombo.CuentaNoAbierta, typeof(ConflictObjectResult))]
    [InlineData(EstadoVentaCombo.ComboNoDisponible, typeof(ConflictObjectResult))]
    [InlineData(EstadoVentaCombo.EleccionInvalida, typeof(BadRequestObjectResult))]
    [InlineData(EstadoVentaCombo.PedidoNoExiste, typeof(NotFoundObjectResult))]
    public async Task AgregarCombo_NoSePudo_RetornaSuCodigo(EstadoVentaCombo estado, Type tipo)
    {
        repoMock.Setup(r => r.AgregarCombo(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<IReadOnlyList<EleccionGrupo>>(), It.IsAny<int>()))
            .ReturnsAsync(new ResultadoVentaCombo(estado, "motivo"));

        var r = await Sut().AgregarCombo(venta);

        r.Should().BeOfType(tipo);
        Respuestas.Leer(r, "message").Should().Be("motivo");
    }

    [Fact]
    public async Task AgregarCombo_SinStock_TraeElCodigo()
    {
        repoMock.Setup(r => r.AgregarCombo(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<IReadOnlyList<EleccionGrupo>>(), It.IsAny<int>()))
            .ReturnsAsync(new ResultadoVentaCombo(EstadoVentaCombo.SinStock, "No hay stock"));

        Respuestas.Leer(await Sut().AgregarCombo(venta), "codigo").Should().Be("SIN_STOCK");
    }

    [Fact]
    public async Task AgregarCombo_SinUsuario_Retorna401SinVender()
    {
        (await Sut(idUsuario: null).AgregarCombo(venta)).Should().BeOfType<UnauthorizedObjectResult>();
        repoMock.Verify(x => x.AgregarCombo(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<IReadOnlyList<EleccionGrupo>>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task AgregarCombo_RepositorioFalla_Retorna500()
    {
        repoMock.Setup(r => r.AgregarCombo(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<IReadOnlyList<EleccionGrupo>>(), It.IsAny<int>()))
            .ThrowsAsync(new Exception("caída"));

        (await Sut().AgregarCombo(venta)).Should().BeOfType<ObjectResult>().Which.StatusCode.Should().Be(500);
    }

    [Fact]
    public async Task QuitarCombo_Hecho_Retorna200ConElStockDevuelto()
    {
        repoMock.Setup(r => r.QuitarCombo(3, 2))
            .ReturnsAsync(new ResultadoVentaCombo(EstadoVentaCombo.Hecho, null, null, null, new Dictionary<int, int> { [1] = 144 }, 0m));

        var r = await Sut().QuitarCombo(new QuitarComboDTO { idPedidoCombo = 3 });

        r.Should().BeOfType<OkObjectResult>();
        Respuestas.Leer(r, "data").Should().BeOfType<VentaComboRespuestaDTO>().Which.stock.Single().stock.Should().Be(144);
    }

    [Fact]
    public async Task QuitarCombo_NoExiste_Retorna404()
    {
        repoMock.Setup(r => r.QuitarCombo(It.IsAny<int>(), It.IsAny<int>()))
            .ReturnsAsync(new ResultadoVentaCombo(EstadoVentaCombo.ComboVendidoNoExiste, "No está"));

        (await Sut().QuitarCombo(new QuitarComboDTO { idPedidoCombo = 3 })).Should().BeOfType<NotFoundObjectResult>();
    }

    // ---------- Editar la composición ----------

    private static ComboActualizarDTO ConGrupos(decimal precio, bool mezcla = true) => new()
    {
        idCombo = 7, nombreCombo = "Cubetazo surtido", precioVenta = precio,
        grupos = new List<ComboGrupoCrearDTO>
        {
            new() { nombreGrupo = "Cervezas", cantidad = 6, permiteMezcla = mezcla, opciones = new List<int> { 1, 3 } },
            new() { nombreGrupo = "Pasabocas", cantidad = 1, opciones = new List<int> { 2 } }
        }
    };

    private void PreciosConLight() =>
        repoMock.Setup(r => r.PreciosProductosActivos(It.IsAny<IEnumerable<int>>()))
            .ReturnsAsync(new Dictionary<int, decimal> { [1] = 5000m, [2] = 4000m, [3] = 5500m });

    [Fact]
    public async Task PutCombo_ConGrupos_ReemplazaLaComposicion()
    {
        repoMock.Setup(r => r.Obtener(7)).ReturnsAsync(Combo());
        repoMock.Setup(r => r.NombreEnUso(It.IsAny<string>(), 7)).ReturnsAsync(false);
        PreciosConLight();

        var r = await Sut().PutCombo(ConGrupos(32000m));

        r.Should().BeOfType<OkObjectResult>();
        repoMock.Verify(x => x.ReemplazarComposicionConAuditoria(
            It.Is<Combos>(c => c.nombreCombo == "Cubetazo surtido" && c.precioVenta == 32000m),
            It.Is<List<ComboGrupos>>(g => g.Count == 2 && g[0].permiteMezcla && g[0].opciones.Count == 2),
            It.Is<Auditorias>(a => a.accion == "UPDATE" && a.datosNuevos!.Contains("Cubetazo surtido"))), Times.Once);
        repoMock.Verify(x => x.ActualizarConAuditoria(It.IsAny<Combos>(), It.IsAny<Auditorias>()), Times.Never);
    }

    [Fact]
    public async Task PutCombo_ConGruposMasCaroQuePorSeparado_Retorna400SinGuardar()
    {
        repoMock.Setup(r => r.Obtener(7)).ReturnsAsync(Combo());
        repoMock.Setup(r => r.NombreEnUso(It.IsAny<string>(), 7)).ReturnsAsync(false);
        PreciosConLight();

        // Por separado: 6 × 5.000 (la opción más barata) + 4.000 = 34.000
        var r = await Sut().PutCombo(ConGrupos(34001m));

        r.Should().BeOfType<BadRequestObjectResult>();
        repoMock.Verify(x => x.ReemplazarComposicionConAuditoria(It.IsAny<Combos>(), It.IsAny<List<ComboGrupos>>(), It.IsAny<Auditorias>()), Times.Never);
    }

    [Fact]
    public async Task PutCombo_ConGrupoSinOpcionesValidas_Retorna400()
    {
        repoMock.Setup(r => r.Obtener(7)).ReturnsAsync(Combo());
        repoMock.Setup(r => r.NombreEnUso(It.IsAny<string>(), 7)).ReturnsAsync(false);
        repoMock.Setup(r => r.PreciosProductosActivos(It.IsAny<IEnumerable<int>>()))
            .ReturnsAsync(new Dictionary<int, decimal> { [1] = 5000m, [2] = 4000m });   // el 3 está inactivo

        (await Sut().PutCombo(ConGrupos(30000m))).Should().BeOfType<BadRequestObjectResult>();
    }
}
