import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';

export interface EmpresaSesion {
  id: string;
  nombre: string;
}

export interface SesionUsuario {
  id: string;
  nombre: string;
  email: string;
}

export interface Sesion {
  usuario: SesionUsuario;
  empresa: EmpresaSesion | null;
  empresas: EmpresaSesion[];
  permisos: string[];
  requiereElegirEmpresa: boolean;
}

interface ErrorApi {
  estado: number;
  mensaje: string;
}

function esErrorApi(error: unknown): error is ErrorApi {
  return typeof error === 'object' && error !== null && 'estado' in error && 'mensaje' in error;
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  readonly sesion = signal<Sesion | null>(null);

  async ingresar(email: string, clave: string): Promise<Sesion> {
    await firstValueFrom(this.http.get<void>('/api/auth/csrf'));
    const sesion = await firstValueFrom(
      this.http.post<Sesion>('/api/auth/ingresar', { email, clave }),
    );
    this.sesion.set(sesion);
    return sesion;
  }

  async elegirEmpresa(empresaId: string): Promise<Sesion> {
    const sesion = await firstValueFrom(
      this.http.post<Sesion>('/api/auth/empresa', { empresaId }),
    );
    this.sesion.set(sesion);
    return sesion;
  }

  async consultarSesion(): Promise<Sesion | null> {
    try {
      const sesion = await firstValueFrom(this.http.get<Sesion>('/api/auth/sesion'));
      this.sesion.set(sesion);
      return sesion;
    } catch (error) {
      this.sesion.set(null);
      if (esErrorApi(error) && (error.estado === 401 || error.estado === 403)) {
        return null;
      }
      throw error;
    }
  }
}