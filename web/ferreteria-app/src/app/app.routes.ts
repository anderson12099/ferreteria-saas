import { Routes } from '@angular/router';

/** Rutas por módulo con carga diferida (P7 §4). Los módulos de negocio se agregan desde P11. */
export const routes: Routes = [
  { path: '', loadComponent: () => import('./features/inicio/inicio').then((m) => m.Inicio) },
  { path: 'poc/impresion', loadComponent: () => import('./features/poc/impresion/impresion').then((m) => m.PocImpresion) },
  { path: '**', redirectTo: '' },
];
