namespace Ferreteria.Modules.Tenancy.Contratos;

public interface IConsultaEmpresa
{
    Task<string?> ObtenerNombreComercialAsync(Guid empresaId, CancellationToken cancellationToken);
}