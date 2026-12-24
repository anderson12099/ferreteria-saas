import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';

function mensajeDeError(error: unknown): string {
  if (typeof error === 'object' && error !== null && 'mensaje' in error && typeof error.mensaje === 'string') {
    return error.mensaje;
  }
  return 'No fue posible iniciar sesión. Intenta de nuevo.';
}

@Component({
  selector: 'app-login',
  imports: [ReactiveFormsModule],
  template: `
    <main class="pagina-login">
      <section class="panel-marca" aria-label="Ferretería 20 de Julio">
        <div class="marca">
          <span class="marca-simbolo" aria-hidden="true">20</span>
          <span class="marca-nombre">FERRETERÍA<br /><strong>20 DE JULIO</strong></span>
        </div>
        <div class="mensaje-marca">
          <p class="sobrelinea">CONTROL DE TU NEGOCIO</p>
          <h2>Todo en su lugar.<br /><em>Todo bajo control.</em></h2>
          <p>Tu espacio de trabajo para administrar la ferretería, el inventario y las ventas.</p>
        </div>
      </section>

      <section class="panel-acceso">
        <div class="acceso-contenido">
          <div class="indicador"><span></span> ACCESO SEGURO</div>
          @if (!seleccionandoEmpresa()) {
            <header>
              <p class="sobrelinea">BIENVENIDO DE NUEVO</p>
              <h1>Inicia sesión</h1>
              <p class="descripcion">Ingresa tus credenciales para continuar.</p>
            </header>
            <form [formGroup]="formulario" (ngSubmit)="ingresar()" novalidate>
              <label for="email">Correo electrónico</label>
              <input
                id="email"
                type="email"
                formControlName="email"
                autocomplete="username"
                placeholder="nombre@ferreteria.com"
                [attr.aria-invalid]="formulario.controls.email.touched && formulario.controls.email.invalid"
                [attr.aria-describedby]="formulario.controls.email.touched && formulario.controls.email.invalid ? 'email-error' : null"
              />
              @if (formulario.controls.email.touched && formulario.controls.email.invalid) {
                <span id="email-error" class="ayuda-campo">Escribe un correo electrónico válido.</span>
              }

              <label for="clave">Contraseña</label>
              <input
                id="clave"
                type="password"
                formControlName="clave"
                autocomplete="current-password"
                placeholder="Ingresa tu contraseña"
                [attr.aria-invalid]="formulario.controls.clave.touched && formulario.controls.clave.invalid"
                [attr.aria-describedby]="formulario.controls.clave.touched && formulario.controls.clave.invalid ? 'clave-error' : null"
              />
              @if (formulario.controls.clave.touched && formulario.controls.clave.invalid) {
                <span id="clave-error" class="ayuda-campo">La contraseña es obligatoria.</span>
              }

              @if (errorMensaje(); as mensaje) {
                <p class="mensaje-error" role="alert">{{ mensaje }}</p>
              }

              <button class="boton-principal" type="submit" [disabled]="formulario.invalid || enviando()">
                {{ enviando() ? 'Verificando…' : 'Continuar' }}
                <span aria-hidden="true">→</span>
              </button>
            </form>
          } @else {
            <header>
              <p class="sobrelinea">UNA ÚLTIMA COSA</p>
              <h1>Elige tu empresa</h1>
              <p class="descripcion">Tu usuario tiene acceso a más de una empresa.</p>
            </header>
            <form (ngSubmit)="confirmarEmpresa()">
              <label for="empresa">Empresa activa</label>
              <select id="empresa" [value]="empresaSeleccionada()" (change)="actualizarEmpresa($event)">
                <option value="" disabled>Selecciona una empresa</option>
                @for (empresa of auth.sesion()?.empresas ?? []; track empresa.id) {
                  <option [value]="empresa.id">{{ empresa.nombre }}</option>
                }
              </select>

              @if (errorMensaje(); as mensaje) {
                <p class="mensaje-error" role="alert">{{ mensaje }}</p>
              }

              <button class="boton-principal" type="submit" [disabled]="!empresaSeleccionada() || enviando()">
                {{ enviando() ? 'Ingresando…' : 'Entrar a la empresa' }}
                <span aria-hidden="true">→</span>
              </button>
              <button class="boton-secundario" type="button" (click)="volverAlIngreso()">Volver al inicio de sesión</button>
            </form>
          }
          <p class="nota-privacidad">Tu sesión está protegida y vinculada a tu empresa.</p>
        </div>
      </section>
    </main>
  `,
  styles: `
    :host { display: block; min-height: 100svh; color: #202923; font-family: 'Segoe UI', sans-serif; }
    .pagina-login { display: grid; min-height: 100svh; grid-template-columns: minmax(0, 1fr) minmax(27rem, 1fr); background: #f4f5f2; }
    .panel-marca { position: relative; display: flex; min-height: 100svh; flex-direction: column; overflow: hidden; padding: 3rem clamp(2rem, 5vw, 5rem); color: #f7f8f5; background: #173d32; }
    .marca { z-index: 1; display: flex; align-items: center; gap: .85rem; }
    .marca-simbolo { display: grid; width: 3rem; aspect-ratio: 1; place-items: center; border: 1px solid #d4aa6d; color: #e6c18a; font-family: Georgia, serif; font-size: 1.2rem; }
    .marca-nombre { font-size: .75rem; line-height: 1.45; letter-spacing: .04em; }
    .mensaje-marca { z-index: 1; max-width: 32rem; margin: auto 0; padding: 5rem 0; }
    .sobrelinea { margin: 0 0 1rem; color: #c4d2c9; font-size: .72rem; font-weight: 700; letter-spacing: .1em; }
    .mensaje-marca h2 { margin: 0; font-family: Georgia, serif; font-size: 3.25rem; font-weight: 400; line-height: 1.12; }
    .mensaje-marca h2 em { color: #e6c18a; font-weight: 400; }
    .mensaje-marca > p:last-child { max-width: 27rem; margin-top: 1.25rem; color: #d5dfd8; font-size: 1rem; line-height: 1.65; }
    .panel-acceso { display: grid; min-width: 0; place-items: center; padding: 3rem clamp(2rem, 6vw, 6rem); }
    .acceso-contenido { width: min(100%, 26rem); }
    .indicador { display: flex; align-items: center; gap: .6rem; margin-bottom: 2.6rem; color: #52635a; font-size: .72rem; font-weight: 700; letter-spacing: .08em; }
    .indicador span { width: .5rem; aspect-ratio: 1; border-radius: 50%; background: #a87031; box-shadow: 0 0 0 4px #efe8dc; }
    .panel-acceso .sobrelinea { color: #52635a; }
    header h1 { margin: 0; color: #202923; font-family: Georgia, serif; font-size: 2.4rem; font-weight: 400; line-height: 1.2; }
    .descripcion { margin: .65rem 0 2rem; color: #5f6c64; font-size: .95rem; line-height: 1.55; }
    form { display: grid; gap: .65rem; }
    label { margin-top: .6rem; color: #303b34; font-size: .86rem; font-weight: 600; }
    input, select { width: 100%; min-height: 3.25rem; padding: .8rem .9rem; border: 1px solid #cbd3cc; border-radius: 5px; outline: none; background: #fff; color: #202923; font: inherit; font-size: .94rem; }
    input::placeholder { color: #737e76; }
    input:focus, select:focus { border-color: #28644c; box-shadow: 0 0 0 3px #dce9e0; }
    input[aria-invalid='true'] { border-color: #a43e35; }
    .ayuda-campo { color: #922f29; font-size: .82rem; line-height: 1.4; }
    .mensaje-error { margin: .3rem 0; padding: .8rem .9rem; border-left: 3px solid #a43e35; background: #f8e9e6; color: #702720; font-size: .88rem; line-height: 1.5; }
    .boton-principal { display: flex; min-height: 3.25rem; align-items: center; justify-content: space-between; margin-top: .9rem; padding: 0 1rem; border: 0; border-radius: 5px; background: #245c45; color: #fff; font: inherit; font-size: .94rem; font-weight: 650; cursor: pointer; }
    .boton-principal:hover:not(:disabled) { background: #194733; }
    .boton-principal:focus-visible, .boton-secundario:focus-visible { outline: 3px solid #28644c; outline-offset: 3px; }
    .boton-principal:disabled { background: #e1e5e1; color: #48534b; cursor: not-allowed; }
    .boton-principal span { font-size: 1.2rem; }
    .boton-secundario { min-height: 2.75rem; margin-top: .35rem; padding: .65rem 0; border: 0; background: transparent; color: #245c45; font: inherit; font-size: .88rem; font-weight: 600; cursor: pointer; }
    .nota-privacidad { margin: 2rem 0 0; color: #59665e; font-size: .8rem; line-height: 1.5; }
    @media (max-width: 900px) {
      .pagina-login { grid-template-columns: minmax(0, 1fr); }
      .panel-marca { min-height: auto; padding: 1.5rem 2rem; }
      .mensaje-marca { padding: 2rem 0 1.5rem; }
      .mensaje-marca h2 { max-width: 32rem; font-size: 2.25rem; }
      .mensaje-marca > p:last-child { display: none; }
      .panel-acceso { padding: 2.5rem 2rem 3rem; }
      .indicador { margin-bottom: 1.8rem; }
    }
    @media (max-width: 480px) {
      .panel-marca { padding: 1.25rem 1.25rem .25rem; }
      .marca-simbolo { width: 2.6rem; }
      .mensaje-marca { padding: 1.4rem 0 1.25rem; }
      .mensaje-marca h2 { max-width: 18rem; font-size: 1.65rem; }
      .panel-acceso { padding: 1.75rem 1.25rem 2rem; }
      .acceso-contenido { width: 100%; }
      .indicador { margin-bottom: 1.5rem; }
      header h1 { font-size: 2rem; }
      .descripcion { margin-bottom: 1.4rem; }
      .nota-privacidad { margin-top: 1.5rem; }
    }
  `,
})
export class Login {
  private readonly formBuilder = inject(FormBuilder);
  private readonly router = inject(Router);
  protected readonly auth = inject(AuthService);
  protected readonly formulario = this.formBuilder.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    clave: ['', Validators.required],
  });
  protected readonly enviando = signal(false);
  protected readonly errorMensaje = signal('');
  protected readonly seleccionandoEmpresa = signal(false);
  protected readonly empresaSeleccionada = signal('');

  protected async ingresar(): Promise<void> {
    if (this.formulario.invalid) {
      this.formulario.markAllAsTouched();
      return;
    }

    await this.procesar(async () => {
      const sesion = await this.auth.ingresar(
        this.formulario.controls.email.value,
        this.formulario.controls.clave.value,
      );
      if (sesion.requiereElegirEmpresa) {
        this.seleccionandoEmpresa.set(true);
        return;
      }
      await this.router.navigateByUrl('/productos');
    });
  }

  protected actualizarEmpresa(event: Event): void {
    this.empresaSeleccionada.set((event.target as HTMLSelectElement).value);
  }

  protected async confirmarEmpresa(): Promise<void> {
    const empresaId = this.empresaSeleccionada();
    if (!empresaId) return;

    await this.procesar(async () => {
      await this.auth.elegirEmpresa(empresaId);
      await this.router.navigateByUrl('/productos');
    });
  }

  protected volverAlIngreso(): void {
    this.seleccionandoEmpresa.set(false);
    this.empresaSeleccionada.set('');
    this.errorMensaje.set('');
  }

  private async procesar(accion: () => Promise<void>): Promise<void> {
    this.enviando.set(true);
    this.errorMensaje.set('');
    try {
      await accion();
    } catch (error) {
      this.errorMensaje.set(mensajeDeError(error));
    } finally {
      this.enviando.set(false);
    }
  }
}