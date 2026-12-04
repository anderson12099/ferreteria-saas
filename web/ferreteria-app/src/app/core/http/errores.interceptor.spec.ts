import { HttpErrorResponse } from '@angular/common/http';
import { aErrorApi } from './errores.interceptor';

describe('aErrorApi', () => {
  it('traduce la falta de conexión', () => {
    const r = aErrorApi(new HttpErrorResponse({ status: 0 }));
    expect(r.codigo).toBe('RED.SIN_CONEXION');
  });

  it('usa el código y el detalle de ProblemDetails', () => {
    const r = aErrorApi(
      new HttpErrorResponse({ status: 409, error: { title: 'Conflicto', detail: 'La caja está cerrada', codigo: 'POS.CAJA_CERRADA' } }),
    );
    expect(r).toEqual({ estado: 409, codigo: 'POS.CAJA_CERRADA', mensaje: 'La caja está cerrada', errores: undefined });
  });

  it('usa un mensaje genérico si no hay detalle', () => {
    const r = aErrorApi(new HttpErrorResponse({ status: 500, error: null }));
    expect(r.mensaje).toContain('error inesperado');
    expect(r.codigo).toBe('HTTP.500');
  });
});
