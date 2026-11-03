namespace Ferreteria.SharedKernel.Datos;

/// <summary>
/// Marca las entidades que pertenecen a una empresa (tenant). A todas se les aplica:
/// filtro global por empresa, asignación automática de tenant_id al insertar y RLS en la base (ADR-017).
/// </summary>
public interface IEntidadEmpresa
{
    Guid TenantId { get; }
}
