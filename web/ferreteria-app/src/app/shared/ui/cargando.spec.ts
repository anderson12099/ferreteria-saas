import { TestBed } from '@angular/core/testing';
import { Cargando } from './cargando';

describe('Cargando', () => {
  it('anuncia el estado y muestra un mensaje configurable', async () => {
    await TestBed.configureTestingModule({ imports: [Cargando] }).compileComponents();
    const fixture = TestBed.createComponent(Cargando);
    fixture.componentRef.setInput('mensaje', 'Cargando productos');
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('[role="status"]').getAttribute('aria-busy')).toBe('true');
    expect(fixture.nativeElement.textContent).toContain('Cargando productos');
  });
});