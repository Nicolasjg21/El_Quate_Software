using ElQuateDePatty.Services;
using FluentAssertions;
using Xunit;

namespace Backend.Tests.Services;

/// <summary>
/// Reparto del precio de un combo entre sus unidades: pesos enteros, proporcional al precio de carta,
/// residuo por el método del mayor resto, y las líneas siempre suman exactamente el precio del combo.
/// </summary>
public class RepartoComboTests
{
    private static decimal Suma(IEnumerable<ComponenteCombo> lineas) => lineas.Sum(l => l.cantidad * l.precioUnitario);

    [Fact]
    public void CubetazoDeSeisPoker_DivisionNoExacta_ElResiduoVaALasPrimerasUnidades()
    {
        // 28.000 / 6 = 4.666,67: cuatro unidades a 4.667 y dos a 4.666.
        var lineas = RepartoCombo.Repartir(28000m, new[] { new ComponenteCombo(1, 6, 5000m) });

        lineas.Should().Equal(new ComponenteCombo(1, 4, 4667m), new ComponenteCombo(1, 2, 4666m));
        Suma(lineas).Should().Be(28000m);
    }

    [Fact]
    public void CervezasMasPasabocas_ProporcionalAlPrecioDeCarta()
    {
        // 6 Poker ($5.000) + Todo Rico ($4.000) = $34.000 por separado; el combo vale $32.000.
        var lineas = RepartoCombo.Repartir(32000m, new[] { new ComponenteCombo(1, 6, 5000m), new ComponenteCombo(2, 1, 4000m) });

        lineas.Should().Equal(new ComponenteCombo(1, 6, 4706m), new ComponenteCombo(2, 1, 3764m));
        Suma(lineas).Should().Be(32000m);
    }

    [Fact]
    public void PrecioIgualAlDeCarta_CadaUnidadQuedaConSuPrecio()
    {
        var lineas = RepartoCombo.Repartir(16000m, new[] { new ComponenteCombo(1, 2, 6000m), new ComponenteCombo(2, 1, 4000m) });

        lineas.Should().Equal(new ComponenteCombo(1, 2, 6000m), new ComponenteCombo(2, 1, 4000m));
    }

    [Theory]
    [InlineData(78000, 6, 14000, 0, 0, 0)]
    [InlineData(295000, 1, 264000, 6, 6500, 0)]
    [InlineData(9000, 1, 6000, 1, 4000, 0)]
    [InlineData(23000, 2, 10000, 1, 3500, 0)]
    [InlineData(115000, 1, 110000, 1, 10000, 0)]
    [InlineData(31000, 1, 14000, 1, 14000, 1)]
    [InlineData(1, 3, 5000, 2, 3000, 0)]
    public void SiempreSumaExactoElPrecioDelCombo_ConPrecioEntero(int precio, int c1, int p1, int c2, int p2, int c3)
    {
        var componentes = new List<ComponenteCombo> { new(1, c1, p1) };
        if (c2 > 0) componentes.Add(new ComponenteCombo(2, c2, p2));
        if (c3 > 0) componentes.Add(new ComponenteCombo(3, c3, 4000m));

        var lineas = RepartoCombo.Repartir(precio, componentes);

        Suma(lineas).Should().Be(precio);
        lineas.Should().OnlyContain(l => l.precioUnitario >= 0 && l.precioUnitario == Math.Truncate(l.precioUnitario));
        lineas.Sum(l => l.cantidad).Should().Be(c1 + c2 + c3);
    }

    [Fact]
    public void MismoProductoConDosPrecios_VaEnLineasSeparadas()
    {
        // 10.001 entre 2 unidades iguales: 5.001 y 5.000.
        var lineas = RepartoCombo.Repartir(10001m, new[] { new ComponenteCombo(1, 2, 6000m) });

        lineas.Should().HaveCount(2);
        lineas.Select(l => l.precioUnitario).Should().BeEquivalentTo(new[] { 5001m, 5000m });
    }

    [Fact]
    public void SinPreciosDeCarta_SeRepartePorIgual()
    {
        var lineas = RepartoCombo.Repartir(10m, new[] { new ComponenteCombo(1, 3, 0m) });

        Suma(lineas).Should().Be(10m);
        lineas.Should().Equal(new ComponenteCombo(1, 1, 4m), new ComponenteCombo(1, 2, 3m));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1000.5)]
    public void PrecioNegativoOConDecimales_SeRechaza(double precio)
    {
        var accion = () => RepartoCombo.Repartir((decimal)precio, new[] { new ComponenteCombo(1, 1, 5000m) });

        accion.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void ComponenteSinUnidades_SeRechaza()
    {
        var accion = () => RepartoCombo.Repartir(1000m, new[] { new ComponenteCombo(1, 0, 5000m) });

        accion.Should().Throw<ArgumentException>();
    }
}
