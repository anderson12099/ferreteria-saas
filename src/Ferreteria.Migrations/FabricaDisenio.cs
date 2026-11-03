using Ferreteria.Composicion;
using Ferreteria.SharedKernel;
using Ferreteria.SharedKernel.Datos;
using Microsoft.EntityFrameworkCore.Design;

namespace Ferreteria.Migrations;

/// <summary>Usada por `dotnet ef` para construir el AppDbContext en tiempo de diseño.</summary>
internal sealed class FabricaDisenio : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args) =>
        ConfiguracionDatos.CrearContexto(CadenasConexion.Propietario(args), new ContextoEmpresa(), ModulosDelSistema.Todos);
}
