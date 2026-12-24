import { TestBed } from '@angular/core/testing';
import { EstadoError } from './estado-error';

describe('EstadoError', () => {
  it('muestra el error en una alerta accesible y emite al reintentar', async () => {
    await TestBed.configureTestingModule({ imports: [EstadoError] }).compileComponents();
    const fixture = TestBed.createComponent(EstadoError);
    fixture.componentRef.setInput('titulo', 'No se pudo cargar el inventario');
    fixture.componentRef.setInput('mensaje', 'Verifica tu conexión.');
    const reintentar = vi.fn();
    fixture.componentInstance.reintentar.subscribe(reintentar);
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('[role="alert"]')).toBeTruthy();
    expect(fixture.nativeElement.textContent).toContain('No se pudo cargar el inventario');
    fixture.nativeElement.querySelector('button').click();
    expect(reintentar).toHaveBeenCalledOnce();
  });
});