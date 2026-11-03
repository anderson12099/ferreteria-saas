import { Component, OnInit, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { SaludService } from '../../core/config/salud.service';

/**
 * Pantalla temporal de la base técnica (P10.1): verifica la cadena
 * navegador → Vercel → API .NET → Supabase. Se reemplaza en P10.4.
 */
@Component({
  selector: 'app-inicio',
  imports: [RouterLink],
  template: `
    <main class="contenedor">
      <h1>Ferretería SaaS — base técnica</h1>
      <p>Estado de la conexión con la API y la base de datos:</p>
      @if (salud.cargando()) {
        <p>Consultando…</p>
      } @else if (salud.error(); as e) {
        <p class="error">{{ e.mensaje }} ({{ e.codigo }})</p>
      } @else if (salud.estado(); as s) {
        <ul>
          <li>Estado: <strong>{{ s.estado }}</strong></li>
          <li>Versión: {{ s.version }} · Ambiente: {{ s.ambiente }}</li>
          <li>Base de datos: {{ s.baseDeDatos }}</li>
          <li>Rol sin bypass de RLS: {{ s.rolSinBypassRls === null ? 'no verificado' : s.rolSinBypassRls ? 'sí' : 'NO — revisar' }}</li>
        </ul>
      }
      <button type="button" (click)="salud.consultar()">Volver a consultar</button>
      <p><a routerLink="/poc/impresion">Prueba de impresión de recibo (80 mm)</a></p>
    </main>
  `,
  styles: `
    .contenedor { max-width: 40rem; margin: 2rem auto; padding: 0 1rem; font-family: system-ui, sans-serif; }
    .error { color: #b91c1c; }
  `,
})
export class Inicio implements OnInit {
  protected readonly salud = inject(SaludService);

  ngOnInit(): void {
    this.salud.consultar();
  }
}
