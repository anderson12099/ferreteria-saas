import { TestBed } from '@angular/core/testing';
import { EstadoVacio } from './estado-vacio';

describe('EstadoVacio', () => {
  it('muestra el contenido configurable en una región de estado accesible', async () => {
    await TestBed.configureTestingModule({ imports: [EstadoVacio] }).compileComponents();
    const fixture = TestBed.createComponent(EstadoVacio);
    fixture.componentRef.setInput('titulo', 'No hay productos');
    fixture.componentRef.setInput('mensaje', 'Prueba con otra búsqueda.');
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('[role="status"]')).toBeTruthy();
    expect(fixture.nativeElement.textContent).toContain('No hay productos');
    expect(fixture.nativeElement.textContent).toContain('Prueba con otra búsqueda.');
  });
});