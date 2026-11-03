import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { catchError, throwError } from 'rxjs';

/** Error de la API normalizado a partir de ProblemDetails (RFC 9457). */
export interface ErrorApi {
  estado: number;
  codigo: string;
  mensaje: string;
  errores?: Record<string, string[]>;
}

const MENSAJE_GENERICO = 'Ocurrió un error inesperado. Intenta de nuevo.';

export function aErrorApi(error: HttpErrorResponse): ErrorApi {
  if (error.status === 0) {
    return { estado: 0, codigo: 'RED.SIN_CONEXION', mensaje: 'No hay conexión con el servidor.' };
  }
  const problema = (error.error ?? {}) as { title?: string; detail?: string; codigo?: string; errors?: Record<string, string[]> };
  return {
    estado: error.status,
    codigo: problema.codigo ?? `HTTP.${error.status}`,
    mensaje: problema.detail ?? problema.title ?? MENSAJE_GENERICO,
    errores: problema.errors,
  };
}

/** Convierte cualquier error HTTP en ErrorApi para que las pantallas no interpreten respuestas crudas. */
export const erroresInterceptor: HttpInterceptorFn = (req, next) =>
  next(req).pipe(catchError((error: unknown) => throwError(() => (error instanceof HttpErrorResponse ? aErrorApi(error) : error))));
