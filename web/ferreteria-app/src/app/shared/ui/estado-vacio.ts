import { Component, input } from '@angular/core';

@Component({
  selector: 'app-estado-vacio',
  standalone: true,
  template: `
    <section class="estado-vacio" role="status" aria-live="polite">
      <h2>{{ titulo() }}</h2>
      <p>{{ mensaje() }}</p>
    </section>
  `,
  styles: `
    :host { display: block; }
    .estado-vacio { padding: 2rem 1rem; text-align: center; color: var(--p-text-color, #202a24); }
    h2 { margin: 0 0 .5rem; font-size: 1.125rem; font-weight: 600; }
    p { margin: 0; color: var(--p-text-muted-color, #68756c); line-height: 1.5; }
  `,
})
export class EstadoVacio {
  readonly titulo = input('Sin resultados');
  readonly mensaje = input('No hay elementos para mostrar.');
}