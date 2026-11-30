using Xunit;

namespace Backend.Tests.Repositories;

/// <summary>RegistrarMovimiento requiere SQL Server (transacción y sp_getapplock); no se prueba con InMemory.</summary>
public class KardexRegistrarMovimientoTests
{
    [Fact(Skip = "Requiere SQL Server real (sp_getapplock y transacción); se cubre con Postman y con KardexMovimientosTests.")]
    public void RegistrarMovimiento_RequiereSqlServer() { }
}
