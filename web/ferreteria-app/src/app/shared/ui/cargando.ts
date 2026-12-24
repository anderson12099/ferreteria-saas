import { Component, input } from '@angular/core';

@Component({
  selector: 'app-cargando',
  standalone: true,
  template: `
    <div class="cargando" role="status" aria-live="polite" aria-busy="true">
      <span class="indicador" aria-hidden="true"></span>
      <span>{{ mensaje() }}</span>
    </div>
  `,
  styles: `
    :host { display: block; }
    .cargando { display: flex; align-items: center; justify-content: center; gap: .75rem; min-height: 5rem; color: var(--p-text-muted-color, #68756c); }
    .indicador { width: 1.25rem; aspect-ratio: 1; border: 2px solid currentColor; border-right-color: transparent; border-radius: 50%; animation: girar .8s linear infinite; }
    @keyframes girar { to { transform: rotate(360deg); } }
    @media (prefers-reduced-motion: reduce) { .indicador { animation-duration: 2s; } }
  `,
})
export class Cargando {
  readonly mensaje = input('Cargando...');
}