import { Routes } from '@angular/router';
import { requiereSesion } from './core/auth/requiere-sesion.guard';

/** Rutas por módulo con carga diferida (P7 §4). Los módulos de negocio se agregan desde P11. */
export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'login' },
  { path: 'login', loadComponent: () => import('./features/auth/login').then((m) => m.Login) },
  { path: 'productos', canActivate: [requiereSesion], loadComponent: () => import('./features/inventario/productos/productos').then((m) => m.Productos) },
  { path: 'poc/salud', loadComponent: () => import('./features/inicio/inicio').then((m) => m.Inicio) },
  { path: 'poc/impresion', loadComponent: () => import('./features/poc/impresion/impresion').then((m) => m.PocImpresion) },
  { path: '**', redirectTo: 'login' },
];
