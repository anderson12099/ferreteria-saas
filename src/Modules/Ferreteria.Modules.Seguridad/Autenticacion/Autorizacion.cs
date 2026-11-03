using Ferreteria.SharedKernel.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;

namespace Ferreteria.Modules.Seguridad.Autenticacion;

internal sealed record PermisoRequirement(string Codigo) : IAuthorizationRequirement;

/// <summary>Verifica que la membresía activa tenga el permiso (ADR-020). Sin permiso → 403.</summary>
internal sealed class PermisoHandler(ServicioPermisos permisos, IHttpContextAccessor accesor)
    : AuthorizationHandler<PermisoRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PermisoRequirement requirement)
    {
        var empresa = context.User.FindFirst(Reclamos.Empresa)?.Value;
        var membresia = context.User.FindFirst(Reclamos.Membresia)?.Value;
        if (!Guid.TryParse(empresa, out var empresaId) || !Guid.TryParse(membresia, out var membresiaId))
        {
            return;
        }

        var ct = accesor.HttpContext?.RequestAborted ?? CancellationToken.None;
        var concedidos = await permisos.ObtenerAsync(empresaId, membresiaId, ct);
        if (concedidos.Contains(requirement.Codigo))
        {
            context.Succeed(requirement);
        }
    }
}
