import { Component } from '@angular/core';

@Component({
  selector: 'app-productos',
  template: `
    <main class="productos">
      <p class="sobrelinea">INVENTARIO</p>
      <h1>fsfsdf</h1>
      <p>sponible cuando el módulo de inventario publique su API.</p>
    </main>
  `,
  styles: `
    :host { display: block; min-height: 100vh; background: #f7f8f4; color: #202a24; font-family: 'Segoe UI', sans-serif; }
    .productos { max-width: 54rem; margin: 0 auto; padding: clamp(2rem, 7vw, 5rem) 1.5rem; }
    .sobrelinea { color: #68756c; font-size: .72rem; font-weight: 700; letter-spacing: .12em; }
    h1 { margin: .3rem 0 1rem; font-family: Georgia, serif; font-size: 2.6rem; font-weight: 400; }
    .productos > p:last-child { max-width: 38rem; color: #5f6d63; line-height: 1.65; }
  `,
})
export class Productos {}