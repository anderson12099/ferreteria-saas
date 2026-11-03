using Ferreteria.SharedKernel.Datos;
using Microsoft.EntityFrameworkCore;

namespace Ferreteria.Modules.Seguridad.Autenticacion;

/// <summary>Fila devuelta por la función seg.membresias_de_usuario (SECURITY DEFINER, ver SeguridadBaseDatos).</summary>
internal sealed class MembresiaResumen
{
    public Guid MembresiaId { get; set; }

    public Guid EmpresaId { get; set; }

    public string NombreComercial { get; set; } = string.Empty;

    public string EstadoMembresia { get; set; } = string.Empty;

    public string EstadoEmpresa { get; set; } = string.Empty;

    public bool Utilizable => EstadoMembresia == "activa" && EstadoEmpresa != "cancelada";
}

/// <summary>
/// Al iniciar sesión todavía no hay empresa activa, así que RLS no deja leer seg.membresia.
/// La función, con permisos del propietario, devuelve solo las membresías del usuario indicado,
/// y la aplicación la llama únicamente después de verificar la contraseña o desde una sesión válida.
/// </summary>
internal sealed class ServicioMembresias(AppDbContext db)
{
    public async Task<IReadOnlyList<MembresiaResumen>> DeUsuarioAsync(Guid usuarioId, CancellationToken ct)
    {
        // Si la petición ya tiene empresa activa (por ejemplo, al cambiar de empresa), toda consulta debe ir
        // en transacción (ExigirTransaccionInterceptor); se abre una corta si el llamador no tiene una.
        await using var tx = db.EmpresaId is not null && db.Database.CurrentTransaction is null
            ? await db.Database.BeginTransactionAsync(ct)
            : null;

        var filas = await db.Database
            .SqlQuery<MembresiaResumen>(
                $"""
                 select membresia_id as "MembresiaId", empresa_id as "EmpresaId",
                        nombre_comercial as "NombreComercial", estado_membresia as "EstadoMembresia",
                        estado_empresa as "EstadoEmpresa"
                 from seg.membresias_de_usuario({usuarioId})
                 """)
            .ToListAsync(ct);

        if (tx is not null)
        {
            await tx.CommitAsync(ct);
        }

        return filas.OrderBy(f => f.NombreComercial, StringComparer.OrdinalIgnoreCase).ToList();
    }
}
