using Ferreteria.Modules.Tenancy.Dominio;
using Ferreteria.SharedKernel.Datos;
using Ferreteria.SharedKernel.Seguridad;
using Ferreteria.SharedKernel.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Ferreteria.Modules.Tenancy.Endpoints;

internal sealed record SucursalResumen(Guid Id, string Codigo, string Nombre, string? Ciudad, bool Activa);

/// <summary>Primer endpoint de negocio: recorre toda la cadena sesión → empresa → permiso → transacción → RLS.</summary>
internal static class SucursalesEndpoints
{
    public static IEndpointRouteBuilder MapSucursales(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/ten").WithTags("Empresas").ConEmpresa();

        grupo.MapGet("/sucursales", async (AppDbContext db, CancellationToken ct) =>
                TypedResults.Ok(await db.Set<Sucursal>()
                    .AsNoTracking()
                    .OrderBy(s => s.Codigo)
                    .Select(s => new SucursalResumen(s.Id, s.Codigo, s.Nombre, s.Ciudad, s.Activa))
                    .ToListAsync(ct)))
            .RequierePermiso(CatalogoPermisos.SucursalesVer);

        return app;
    }
}
