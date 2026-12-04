import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { ErrorApi } from '../http/errores.interceptor';

/** Respuesta de GET /api/salud (P8 §2.4). */
export interface EstadoSalud {
  estado: 'ok' | 'degradado';
  version: string;
  ambiente: string;
  baseDeDatos: 'ok' | 'error' | 'no_configurada';
  rolSinBypassRls: boolean | null;
}

@Injectable({ providedIn: 'root' })
export class SaludService {
  private readonly http = inject(HttpClient);

  readonly estado = signal<EstadoSalud | null>(null);
  readonly error = signal<ErrorApi | null>(null);
  readonly cargando = signal(false);

  consultar(): void {
    this.cargando.set(true);
    this.error.set(null);
    this.http.get<EstadoSalud>('/api/salud').subscribe({
      next: (r) => {
        this.estado.set(r);
        this.cargando.set(false);
      },
      error: (e: ErrorApi) => {
        this.error.set(e);
        this.cargando.set(false);
      },
    });
  }
}
