import { Component } from '@angular/core';

/**
 * Prueba de concepto de impresión (P10.1, RG-08): recibo HTML de 80 mm.
 * Probar con la impresora térmica real en Chrome:
 *   chrome.exe --kiosk-printing --app=<url>/poc/impresion
 * Con --kiosk-printing, window.print() imprime sin diálogo en la impresora predeterminada.
 * Datos de ejemplo: no es una venta real.
 */
@Component({
  selector: 'app-poc-impresion',
  template: `
    <div class="acciones no-imprimir">
      <button type="button" (click)="imprimir()">Imprimir recibo de prueba</button>
      <p>Configura la impresora térmica como predeterminada y el papel en 80 mm.</p>
    </div>
    <section class="recibo">
      <h2>FERRETERÍA DE PRUEBA</h2>
      <p>Recibo C1-000001 · {{ fecha }}</p>
      <hr />
      <table>
        <tr><td>Tornillo 5 mm × 100</td><td class="der">$35.000</td></tr>
        <tr><td>Cable 2,5 mm × 12,5 m</td><td class="der">$15.000</td></tr>
        <tr><td>Cemento × 3,250 kg</td><td class="der">$2.600</td></tr>
      </table>
      <hr />
      <p class="der"><strong>TOTAL $52.600</strong></p>
      <p class="der">Efectivo $60.000 · Cambio $7.400</p>
      <hr />
      <p class="centro">Documento no válido como factura</p>
    </section>
  `,
  styles: `
    .recibo { width: 72mm; font: 12px/1.3 monospace; margin: 0 auto; }
    .recibo h2 { font-size: 14px; text-align: center; margin: 0 0 4px; }
    table { width: 100%; border-collapse: collapse; }
    .der { text-align: right; }
    .centro { text-align: center; }
    .acciones { max-width: 40rem; margin: 1rem auto; font-family: system-ui, sans-serif; }
    @media print {
      .no-imprimir { display: none; }
      @page { size: 80mm auto; margin: 0; }
    }
  `,
})
export class PocImpresion {
  protected readonly fecha = new Date().toLocaleString('es-CO', { timeZone: 'America/Bogota' });

  protected imprimir(): void {
    window.print();
  }
}
