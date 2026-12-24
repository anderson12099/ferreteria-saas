import { Component, input, output } from '@angular/core';

@Component({
  selector: 'app-estado-error',
  standalone: true,
  template: `
    <section class="estado-error" role="alert">
      <h2>{{ titulo() }}</h2>
      <p>{{ mensaje() }}</p>
      <button type="button" (click)="reintentar.emit()">Reintentar</button>
    </section>
  `,
  styles: `
    :host { display: block; }
    .estado-error { padding: 1.5rem; border-inline-start: 3px solid var(--p-red-500, #b42318); background: var(--p-red-50, #fff5f4); color: var(--p-text-color, #202a24); }
    h2 { margin: 0 0 .5rem; font-size: 1.125rem; font-weight: 600; }
    p { margin: 0 0 1rem; line-height: 1.5; }
    button { min-height: 2.75rem; padding: .5rem .875rem; border: 1px solid currentColor; border-radius: 4px; background: transparent; color: inherit; font: inherit; font-weight: 600; cursor: pointer; }
    button:focus-visible { outline: 3px solid var(--p-primary-color, #326b50); outline-offset: 2px; }
  `,
})
export class EstadoError {
  readonly titulo = input('No se pudo completar la solicitud');
  readonly mensaje = input('Intenta de nuevo.');
  readonly reintentar = output<void>();
}