import { HttpInterceptorFn } from '@angular/common/http';

/** Envía un id de correlación en cada petición para unir logs de frontend y backend (P7 §7). */
export const correlacionInterceptor: HttpInterceptorFn = (req, next) => {
  if (!req.url.startsWith('/api/')) {
    return next(req);
  }
  return next(req.clone({ setHeaders: { 'X-Correlation-Id': crypto.randomUUID() } }));
};
