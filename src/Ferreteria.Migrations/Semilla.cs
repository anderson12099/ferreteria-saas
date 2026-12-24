using Ferreteria.Composicion;
using Ferreteria.Modules.Seguridad.Contratos;
using Ferreteria.Modules.Tenancy.Contratos;
using Ferreteria.SharedKernel;
using Ferreteria.SharedKernel.Datos;

namespace Ferreteria.Migrations;

public sealed record DatosSemilla(
    string NombreComercial,
    string RazonSocial,
    string Nit,
    short? DigitoVerificacion,
    string CorreoAdministrador,
    string NombreAdministrador,
    string ClaveAdministrador);

/// <summary>
/// Crea una empresa con su sucursal, bodega, roles de plantilla y usuario Administrador (rol propietario).
/// Mientras no exista la administración de plataforma, es la forma de dar de alta una ferretería.
/// </summary>
public static class Semilla
{
    public static async Task<Guid> CrearEmpresaAsync(string cadenaPropietario, DatosSemilla datos, CancellationToken ct)
    {
        var contexto = new ContextoEmpresa();
        await using var db = ConfiguracionDatos.CrearContexto(cadenaPropietario, contexto, ModulosDelSistema.Todos);

        var existente = await AltaEmpresa.BuscarIdAsync(db, "NIT", datos.Nit, ct);
        Guid empresaId;
        if (existente is { } empresaExistente)
        {
            empresaId = empresaExistente;
            contexto.Establecer(empresaId);
        }
        else
        {
            empresaId = await AltaEmpresa.CrearAsync(
                db,
                contexto,
                new DatosAltaEmpresa("NIT", datos.Nit, datos.DigitoVerificacion, datos.RazonSocial, datos.NombreComercial),
                ct);
        }

        await AltaSeguridad.CrearRolesYAdministradorAsync(
            db, datos.CorreoAdministrador, datos.NombreAdministrador, datos.ClaveAdministrador, ct);

        return empresaId;
    }

    /// <summary>Cambia la contraseña de un usuario y lo desbloquea (comando "clave").</summary>
    public static async Task<bool> RestablecerClaveAsync(string cadenaPropietario, string correo, string clave, CancellationToken ct)
    {
        await using var db = ConfiguracionDatos.CrearContexto(cadenaPropietario, new ContextoEmpresa(), ModulosDelSistema.Todos);
        return await AltaSeguridad.RestablecerClaveAsync(db, correo, clave, ct);
    }
}
