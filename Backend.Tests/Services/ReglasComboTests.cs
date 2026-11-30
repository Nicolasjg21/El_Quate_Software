using ElQuateDePatty.Models;
using ElQuateDePatty.Services;
using FluentAssertions;
using Xunit;

namespace Backend.Tests.Services;

/// <summary>Reglas de los combos: precio máximo, estructura y validación de lo que elige el cliente.</summary>
public class ReglasComboTests
{
    // Productos: 1 Club Dorada $6.500 · 2 Club Roja $6.500 · 3 Todo Rico mediano $9.000 · 4 Maní mediano $7.000
    private static readonly Dictionary<int, decimal> precios = new() { [1] = 6500m, [2] = 6500m, [3] = 9000m, [4] = 7000m };

    /// <summary>"6 Club Colombia + pasabocas": 6 cervezas (Dorada o Roja) + 1 pasabocas (Todo Rico o maní).</summary>
    private static Combos Combo(decimal precio = 45000m, bool mezcla = false) => new()
    {
        idCombo = 1, nombreCombo = "6 Club Colombia + pasabocas", precioVenta = precio, estado = true,
        grupos = new List<ComboGrupos>
        {
            new() { idGrupo = 10, nombreGrupo = "Cervezas", cantidad = 6, permiteMezcla = mezcla, orden = 1,
                    opciones = new List<ComboOpciones> { new() { idGrupo = 10, idProducto = 1 }, new() { idGrupo = 10, idProducto = 2 } } },
            new() { idGrupo = 20, nombreGrupo = "Pasabocas", cantidad = 1, orden = 2,
                    opciones = new List<ComboOpciones> { new() { idGrupo = 20, idProducto = 3 }, new() { idGrupo = 20, idProducto = 4 } } }
        }
    };

    private static EleccionGrupo G(int idGrupo, params (int idProducto, int cantidad)[] items) =>
        new(idGrupo, items.Select(i => new EleccionItem(i.idProducto, i.cantidad)).ToList());

    // ---------- Precio ----------

    [Fact]
    public void PrecioSuelto_UsaLaOpcionMasBarataDeCadaGrupo()
    {
        // 6 × 6.500 + 1 × 7.000 (el maní es más barato que el Todo Rico) = 46.000
        ReglasCombo.PrecioSuelto(Combo(), precios).Should().Be(46000m);
    }

    [Theory]
    [InlineData(45000, true)]
    [InlineData(46000, true)]
    [InlineData(46001, false)]
    public void ValidarPrecio_NoPuedeSuperarLoQueCuestaPorSeparado(int precio, bool valido)
    {
        var error = ReglasCombo.ValidarPrecio(Combo(precio), precios);

        (error == null).Should().Be(valido);
    }

    // ---------- Estructura ----------

    [Fact]
    public void ValidarEstructura_ComboCorrecto_EsValido()
    {
        ReglasCombo.ValidarEstructura(Combo(), precios).Should().BeNull();
    }

    [Fact]
    public void ValidarEstructura_MezclaConUnaSolaUnidad_SeRechaza()
    {
        var combo = Combo();
        combo.grupos.Last().permiteMezcla = true;

        ReglasCombo.ValidarEstructura(combo, precios).Should().Contain("mezcla");
    }

    [Fact]
    public void ValidarEstructura_GruposConElMismoNombre_SeRechaza()
    {
        var combo = Combo();
        combo.grupos.Last().nombreGrupo = "cervezas";

        ReglasCombo.ValidarEstructura(combo, precios).Should().NotBeNull();
    }

    [Fact]
    public void ValidarEstructura_ProductoInexistenteOInactivo_SeRechaza()
    {
        var combo = Combo();
        combo.grupos.First().opciones.Add(new ComboOpciones { idGrupo = 10, idProducto = 99 });

        ReglasCombo.ValidarEstructura(combo, precios).Should().Contain("no existe");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1000.5)]
    public void ValidarEstructura_PrecioCeroOConDecimales_SeRechaza(double precio)
    {
        ReglasCombo.ValidarEstructura(Combo((decimal)precio), precios).Should().NotBeNull();
    }

    [Fact]
    public void ValidarEstructura_SinGrupos_SeRechaza()
    {
        var combo = Combo();
        combo.grupos.Clear();

        ReglasCombo.ValidarEstructura(combo, precios).Should().NotBeNull();
    }

    // ---------- Elección del cliente ----------

    [Fact]
    public void ValidarEleccion_Correcta_DevuelveLosProductosADescontar()
    {
        var (error, productos) = ReglasCombo.ValidarEleccion(Combo(), new[] { G(10, (2, 6)), G(20, (4, 1)) });

        error.Should().BeNull();
        productos.Should().Equal(new EleccionItem(2, 6), new EleccionItem(4, 1));
    }

    [Fact]
    public void ValidarEleccion_SinMezcla_DosProductosEnElGrupo_SeRechaza()
    {
        var (error, _) = ReglasCombo.ValidarEleccion(Combo(mezcla: false), new[] { G(10, (1, 3), (2, 3)), G(20, (3, 1)) });

        error.Should().Contain("mismo producto");
    }

    [Fact]
    public void ValidarEleccion_ConMezcla_DosProductosQueSumanLaCantidad_EsValida()
    {
        var (error, productos) = ReglasCombo.ValidarEleccion(Combo(mezcla: true), new[] { G(10, (1, 3), (2, 3)), G(20, (3, 1)) });

        error.Should().BeNull();
        productos.Should().Equal(new EleccionItem(1, 3), new EleccionItem(2, 3), new EleccionItem(3, 1));
    }

    [Theory]
    [InlineData(5)]
    [InlineData(7)]
    public void ValidarEleccion_CantidadDistintaALaDelGrupo_SeRechaza(int cantidad)
    {
        var (error, _) = ReglasCombo.ValidarEleccion(Combo(), new[] { G(10, (1, cantidad)), G(20, (3, 1)) });

        error.Should().Contain("6 unidad");
    }

    [Fact]
    public void ValidarEleccion_ProductoQueNoEsOpcion_SeRechaza()
    {
        var (error, _) = ReglasCombo.ValidarEleccion(Combo(), new[] { G(10, (3, 6)), G(20, (3, 1)) });

        error.Should().Contain("no está entre sus opciones");
    }

    [Fact]
    public void ValidarEleccion_FaltaUnGrupo_SeRechaza()
    {
        var (error, _) = ReglasCombo.ValidarEleccion(Combo(), new[] { G(10, (1, 6)) });

        error.Should().Contain("Falta elegir");
    }

    [Fact]
    public void ValidarEleccion_GrupoDeOtroCombo_SeRechaza()
    {
        var (error, _) = ReglasCombo.ValidarEleccion(Combo(), new[] { G(10, (1, 6)), G(20, (3, 1)), G(99, (1, 1)) });

        error.Should().NotBeNull();
    }

    [Fact]
    public void ValidarEleccion_GrupoRepetido_SeRechaza()
    {
        var (error, _) = ReglasCombo.ValidarEleccion(Combo(), new[] { G(10, (1, 6)), G(10, (1, 6)), G(20, (3, 1)) });

        error.Should().NotBeNull();
    }

    [Fact]
    public void ValidarEleccion_CantidadCeroONegativa_SeRechaza()
    {
        var (error, _) = ReglasCombo.ValidarEleccion(Combo(mezcla: true), new[] { G(10, (1, 7), (2, -1)), G(20, (3, 1)) });

        error.Should().NotBeNull();
    }

    [Fact]
    public void ValidarEleccion_SinElecciones_SeRechaza()
    {
        var (error, _) = ReglasCombo.ValidarEleccion(Combo(), null);

        error.Should().NotBeNull();
    }
}
