namespace Ferreteria.Migrations;

/// <summary>
/// Punto de entrada del migrador. Es una clase con nombre propio (no "Program" con instrucciones de nivel superior)
/// para no chocar con la clase Program de la API en las pruebas, que referencian ambos proyectos.
/// Uso:
///   dotnet run --project src/Ferreteria.Migrations                  → aplica migraciones, RLS y permisos
///   dotnet run --project src/Ferreteria.Migrations -- semilla --empresa "Ferretería 20 de Julio" --nit 900123456 --dv 7
///       --correo admin@ejemplo.com --nombre "Nombre Apellido" --clave "minimo-10-caracteres"
///       Si la empresa ya existe y aún no tiene roles/membresías, completa su aprovisionamiento.
///   Opcional en ambos: --conexion "cadena del rol propietario"
/// </summary>
internal static class Arranque
{
    public static async Task Main(string[] args)
    {
        var cadena = CadenasConexion.Propietario(args);

        if (args.Length > 0 && args[0] == "semilla")
        {
            var empresa = Valor(args, "--empresa");
            var dv = Valor(args, "--dv", string.Empty);
            var datos = new DatosSemilla(
                NombreComercial: empresa,
                RazonSocial: Valor(args, "--razon", empresa),
                Nit: Valor(args, "--nit"),
                DigitoVerificacion: short.TryParse(dv, out var digito) ? digito : null,
                CorreoAdministrador: Valor(args, "--correo"),
                NombreAdministrador: Valor(args, "--nombre"),
                ClaveAdministrador: Valor(args, "--clave"));

            var id = await Semilla.CrearEmpresaAsync(cadena, datos, CancellationToken.None);
            Console.WriteLine($"Empresa aprovisionada: {empresa} ({id}). Ya puedes iniciar sesión con {datos.CorreoAdministrador}.");
            return;
        }

        if (args.Length > 0 && args[0] == "clave")
        {
            // Soporte local: dotnet run --project src/Ferreteria.Migrations -- clave --correo x@y.com --clave "nueva-clave-10+"
            var correo = Valor(args, "--correo");
            var encontrado = await Semilla.RestablecerClaveAsync(cadena, correo, Valor(args, "--clave"), CancellationToken.None);
            Console.WriteLine(encontrado
                ? $"Contraseña actualizada y usuario desbloqueado: {correo}."
                : $"No existe un usuario con el correo {correo}. Créalo con el comando semilla.");
            return;
        }

        Console.WriteLine("Aplicando migraciones y seguridad de la base de datos...");
        await Migrador.EjecutarAsync(cadena, CancellationToken.None);
        Console.WriteLine("Listo: migraciones aplicadas, RLS y permisos de app_runtime verificados.");
    }

    private static string Valor(string[] args, string nombre, string? defecto = null)
    {
        var i = Array.IndexOf(args, nombre);
        return i >= 0 && i + 1 < args.Length
            ? args[i + 1]
            : defecto ?? throw new ArgumentException($"Falta el argumento {nombre}.");
    }
}
