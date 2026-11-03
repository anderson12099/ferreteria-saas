# P1 — Stack tecnológico

**Proyecto:** Plataforma SaaS multiempresa para ferreterías
**Fecha:** 2026-11-02 · **Estado:** Aprobado (2026-11-02). ADR-006 revisado: hosting por etapas (§8)
**Insumos:** cierre de P0 (§0), ADR-000 a ADR-003, `01-contexto-producto.md`

> Precios y versiones verificados el 2026-11-02. Las páginas oficiales de precios de Azure y DigitalOcean no fueron accesibles desde la sesión; los precios provienen de fuentes secundarias de 2026 citadas en §12 y deben confirmarse en la calculadora oficial antes de contratar.

---

## 0. Cierre de P0 (datos que condicionan el stack)

| Dato | Valor | Etiqueta |
|---|---|---|
| País | Colombia (COP, IVA) | Confirmado |
| Facturación electrónica | Fuera del MVP; fase 4 vía proveedor tecnológico autorizado DIAN | Confirmado / API por verificar |
| Situación fiscal actual | La ferretería hoy no emite documento equivalente electrónico POS ni factura electrónica | Confirmado |
| Enfoque de venta | "Algo moderno", no un software POS tradicional → punto de venta web/tablet | Supuesto (interpretación) |
| POS sin internet | Requerido → offline de caja acotado | Confirmado (ADR-001) |
| Cajas simultáneas | 1 a 2 | Supuesto (respuesta "2-1") |
| Equipo | 1 desarrollador + IA; domina .NET, Angular, React | Confirmado |
| Backend | .NET 10 LTS | Confirmado (ADR-002) |
| MVP en uso real | 1 a 3 meses, alcance reducido | Confirmado (ADR-003) |
| Escala | Año 1: 1–5 empresas; año 3: hasta 50; 1–3 sucursales y <15 usuarios por empresa | Supuesto |
| Hardware | Lector USB (teclado), impresora térmica 80 mm, cajón conectado a la impresora | Supuesto |
| Presupuesto nube MVP | < USD 100/mes | Supuesto |
| Comercialización | Plan mensual por empresa + módulos + cargo por sucursal | Supuesto |

> ⚠️ **Riesgo de negocio (no de software):** desde julio de 2024 los comerciantes obligados (responsables de IVA y Régimen Simple) deben expedir documento equivalente electrónico POS o factura electrónica. Si la ferretería está obligada, hoy podría estar incumpliendo, con o sin este sistema. Confírmalo con tu contador; no soy abogado ni contador.

---

## 1. Stack recomendado (resumen)

| Capa | Recomendación | Etiqueta |
|---|---|---|
| Backend | **.NET 10 LTS · ASP.NET Core · EF Core 10** | Aprobado (ADR-002) |
| Frontend | **Angular 21 · PWA (service worker) · PrimeNG** | Propuesta |
| Almacenamiento offline del POS | **IndexedDB vía Dexie.js** | Propuesta |
| App móvil nativa | **No** (la PWA cubre tablets y celulares) | Propuesta |
| Base de datos | **PostgreSQL 18** | Propuesta |
| Caché | **En memoria (`IMemoryCache`)**; Redis solo con > 1 instancia | Propuesta |
| Procesos asíncronos | **`BackgroundService` + tabla de trabajos/outbox en PostgreSQL**; sin broker | Propuesta |
| Archivos | **Supabase Storage** (logos, plantillas Excel, adjuntos), accedido solo desde el backend | Aprobado |
| API | **REST + JSON + OpenAPI** | Propuesta |
| Autenticación | **ASP.NET Core Identity + cookie HttpOnly, mismo dominio** | Propuesta |
| Nube | **Por etapas.** Demo: Vercel Hobby + Supabase Free. Producción: Vercel Pro (o Angular desde el backend) + Azure App Service B1 + Supabase Pro | Aprobado (variante de producción: Decisión pendiente) |
| Contenedores | **Docker solo para desarrollo local y portabilidad**; sin Kubernetes | Propuesta |
| Despliegue | **GitHub (repo privado) + GitHub Actions** | Propuesta |
| Monitoreo | **Serilog + OpenTelemetry → Application Insights** | Propuesta |
| Pruebas | **xUnit + Testcontainers · Vitest · Playwright** | Propuesta |
| Impresión de recibos | **Chrome en modo kiosco con impresión silenciosa** (validar con hardware real) | Decisión pendiente |

**Costo estimado:** demo USD 0. Producción ~USD 58/mes (Vercel Pro 20 + App Service B1 13,14 + Supabase Pro 25) o ~USD 38 sirviendo Angular desde el backend; más tráfico y dominio. Dentro del presupuesto supuesto de USD 100.

```mermaid
flowchart LR
    subgraph Ferreteria["Ferretería"]
        POS["Navegador Chrome / tablet<br/>Angular PWA<br/>IndexedDB (catálogo + cola de ventas)"]
        IMP["Impresora térmica 80 mm<br/>+ cajón"] 
        LEC["Lector de código USB"]
        LEC --> POS --> IMP
    end
    VER["Vercel<br/>Angular PWA (archivos estáticos)<br/>reenvía /api/*"]
    subgraph Azure["Azure"]
        APP["App Service Linux B1<br/>ASP.NET Core .NET 10<br/>siempre encendido"]
        AI["Application Insights"]
        APP -.-> AI
    end
    subgraph Supa["Supabase Pro (misma región)"]
        PG[("PostgreSQL")]
        BLOB[("Storage")]
    end
    APP --> PG
    APP --> BLOB
    POS -- "HTTPS, mismo dominio" --> VER -- "/api/*" --> APP
    GH["GitHub Actions"] -- "despliegue" --> APP
```

---

## 2. Frontend

**Necesidad:** aplicación de gestión con muchos formularios y tablas, más un POS que funcione sin internet, construida y mantenida por una sola persona.

| | **Angular 21** | React 19 + librerías | Blazor (WebAssembly) |
|---|---|---|---|
| Lo dominas | Sí | Sí | Parcial (es .NET) |
| Qué trae incluido | Enrutador, formularios reactivos, inyección de dependencias, cliente HTTP, service worker para PWA, pruebas (Vitest por defecto desde v21) | Solo la vista; hay que elegir y mantener enrutador, formularios, estado, caché de datos | Componentes en C#; comparte modelos con el backend |
| Estructura del código | Opinada: todo se hace igual, lo que ayuda a trabajar con IA y a mantener | Libre: cada decisión es tuya | Opinada |
| Offline / PWA | `@angular/service-worker` oficial | Workbox u otras librerías | Posible, pero descarga inicial pesada (runtime .NET) |
| Tablas y formularios de ERP | PrimeNG (tablas con filtros, virtualización, edición en celda) | MUI, AG Grid, TanStack Table | Pocas librerías maduras gratuitas |
| Riesgo | Signal Forms aún experimental en v21: no usarlo en el MVP | Fragmentación del ecosistema | Ecosistema menor; arranque lento del POS en equipos modestos |

**Recomendación: Angular 21.** Para un ERP con un solo desarrollador, que el framework traiga todo incluido y obligue a una estructura uniforme vale más que la flexibilidad de React. Usar **Reactive Forms** (estables), no Signal Forms. Desde v21 las aplicaciones nuevas son *zoneless* y usan Vitest por defecto.

**Librería de componentes:** PrimeNG (licencia MIT) por su tabla de datos para inventarios grandes. Alternativa: Angular Material (más sobria y con menos componentes de datos).

**Descartado:** app móvil nativa (Flutter, React Native, .NET MAUI). La PWA cubre tablets y celulares; una app nativa duplicaría el trabajo sin que el MVP lo necesite. *Futuro:* reevaluar si los servicios a domicilio requieren funciones del dispositivo que la web no ofrezca.

---

## 3. POS sin internet (implementación de ADR-001)

| Pieza | Tecnología | Función |
|---|---|---|
| Caché de la aplicación | Service worker de Angular | La pantalla de caja carga sin internet |
| Catálogo local | IndexedDB con **Dexie.js** | Productos, precios y códigos de barras descargados por sucursal |
| Cola de ventas | IndexedDB | Ventas pendientes de enviar, con identificador generado en el equipo |
| Sincronización | Servicio Angular + endpoint del backend que acepta reintentos sin duplicar | Envío automático al reconectar |
| Consecutivo | Rango o prefijo por caja | Evita números de recibo repetidos entre cajas |

**Descartado para el MVP:** base de datos local completa con sincronización bidireccional (por ejemplo, SQLite en una app de escritorio). Corresponde a la opción de offline completo, que ADR-001 descartó.

---

## 4. Base de datos

| | **PostgreSQL 18** | SQL Server / Azure SQL | MySQL 8 |
|---|---|---|---|
| Licencia | Libre | Licencia de pago fuera de Azure SQL | Libre |
| Aislamiento entre empresas | Row-Level Security nativo: segunda barrera además del filtro de EF Core | Row-Level Security nativo | Sin RLS |
| Soporte en EF Core | Npgsql, maduro | Nativo | Pomelo (comunitario) |
| Datos flexibles (atributos de producto, configuración por empresa) | `jsonb` indexable | JSON sin tipo nativo indexable | JSON |
| Soporte de la versión | 18.x hasta el 14 de noviembre de 2030 | — | — |
| Portabilidad entre nubes | Total | Limitada | Total |

**Recomendación: PostgreSQL** (18 en desarrollo local; en Supabase, la versión mayor que ofrezca la plataforma — verificar al crear el proyecto y no usar funciones exclusivas de la 18). RLS es relevante para P3, `jsonb` cubre los atributos variables de producto (herramientas, pinturas, tornillería) sin crear tablas especulativas, y no hay costo de licencia ni dependencia de una nube.

---

## 5. Backend: componentes dentro de .NET 10

| Necesidad | Elegido | Motivo / descartado |
|---|---|---|
| Acceso a datos | EF Core 10 + Npgsql | Los filtros globales de consulta hacen que cada consulta lleve el filtro de empresa |
| Migraciones | EF Core Migrations | Integrado; scripts SQL revisables |
| Validación | FluentValidation | Reglas legibles y fáciles de probar |
| Documentación de API | OpenAPI integrado en ASP.NET Core | Permite generar el cliente TypeScript para Angular |
| Importación Excel | **ClosedXML** o MiniExcel (MIT) | **Evitar EPPlus**: requiere licencia comercial |
| Mediador / mapeo | **No usar MediatR ni AutoMapper** | Ambos pasaron a licencia comercial en 2025 y no resuelven un problema real en este tamaño; mapeo manual explícito |
| PDF (cotizaciones, fase 5) | QuestPDF | *Futuro*: verificar licencia comunitaria al llegar a la fase 5 |

---

## 6. Caché y procesos asíncronos

**Necesidad del MVP:** procesar importaciones Excel grandes sin bloquear la pantalla y enviar correos. No hay necesidad demostrada de un broker de mensajes ni de una caché distribuida.

| | **En proceso + tabla en PostgreSQL** | Hangfire | Broker (RabbitMQ / Azure Service Bus) + Redis |
|---|---|---|---|
| Infraestructura adicional | Ninguna | Ninguna (usa PostgreSQL) | 1 a 2 servicios más que operar y pagar |
| Suficiente para | 1 instancia, trabajos de minutos | Reintentos y panel de control listos | Varias instancias, alto volumen |
| Complejidad | Baja | Baja–media | Alta |

**Recomendación:** `BackgroundService` con una tabla de trabajos en PostgreSQL (patrón outbox) e `IMemoryCache`. Si los reintentos y la supervisión se vuelven necesarios, pasar a Hangfire sin cambiar la infraestructura. *Futuro:* Redis y un broker cuando haya más de una instancia del backend.

---

## 7. Autenticación

| | **ASP.NET Core Identity (dentro del backend)** | Keycloak (autoalojado) | Auth0 / Entra External ID |
|---|---|---|---|
| Costo | Incluido | Un servidor más que operar | Cobro por usuario activo |
| Operación | Ninguna adicional | Alta para un solo desarrollador | Ninguna |
| Usuarios por empresa | Modelo propio (alineado con P3) | Realms/organizaciones | Organizaciones |
| Responsabilidad de seguridad | Propia (mitigada usando el framework estándar) | Propia | Del proveedor |

**Recomendación:** ASP.NET Core Identity con **cookie HttpOnly en el mismo dominio**. Angular se sirve desde el mismo App Service, lo que evita CORS y guardar tokens en el navegador. **Offline:** la sesión se renueva mientras se usa; si expira sin internet, la caja sigue vendiendo y pide iniciar sesión antes de sincronizar (las ventas permanecen en la cola). Detalle de roles, permisos y empresas en P3.

---

## 8. Nube, contenedores y despliegue (ADR-006 revisado)

**Decisión (Aprobada):** hosting por etapas. El producto arranca como demo, pero se diseña desde el inicio para producción.

| Componente | Demo (USD 0) | Producción | Motivo |
|---|---|---|---|
| Frontend Angular | Vercel Hobby | Vercel Pro (USD 20) **o** servido desde el backend (USD 0) — *Decisión pendiente hasta salir a producción* | Vercel Hobby es solo para uso no comercial |
| Backend .NET 10 | Local / contenedor de prueba | Azure App Service Linux B1 (USD 13,14), en la región de Supabase | Siempre encendido: `BackgroundService` e importación Excel funcionan sin cambios |
| Base de datos | Supabase Free | Supabase Pro (desde USD 25; copias diarias, 7 días) | Supabase Free se pausa tras 1 semana sin actividad y no tiene copias |
| Archivos | Supabase Storage | Supabase Storage | Incluido en el plan |

**Reglas obligatorias:**
1. Supabase se usa solo como PostgreSQL y almacenamiento; el navegador nunca accede directamente. La API automática de Supabase (Data API) se desactiva o se bloquea.
2. No se usa Supabase Auth: la autenticación sigue en ASP.NET Core Identity (ADR-007).
3. Backend y base de datos en la misma región.
4. Vercel reenvía `/api/*` al backend para mantener un solo dominio (cookie de sesión y POS offline sin CORS).

**Descartado:** backend .NET en Vercel Functions (se apaga sin tráfico, detiene `BackgroundService`, límite de ~4,5 MB por petición); planes gratuitos en producción; Kubernetes y microservicios (sobreingeniería).

- **Contenedores:** `Dockerfile` y `docker-compose` para desarrollo local (PostgreSQL incluido) y como vía de salida hacia otro proveedor.
- **CI/CD:** GitHub Actions (compilar, probar y desplegar). Ambiente de pruebas separado en P8.
- **Costos del año 3** (hasta 50 empresas): se calculan en P8.

## 9. Monitoreo

Serilog (logs estructurados con la empresa, el usuario y la caja en cada evento) + OpenTelemetry → Application Insights. Alertas mínimas: errores 5xx, ventas en cola sin sincronizar más de X horas, fallos de copia de seguridad. El costo de la capa gratuita se verifica en P8.

---

## 10. Pruebas

| Nivel | Herramienta | Prioridad en el MVP |
|---|---|---|
| Unitarias backend | xUnit | Reglas de inventario, totales, caja |
| Integración backend | xUnit + **Testcontainers** (PostgreSQL real) | **Aislamiento entre empresas** y sincronización sin duplicados |
| Unitarias frontend | Vitest (por defecto en Angular 21) | Cálculos del POS, cola offline |
| Extremo a extremo | **Playwright** | Venta completa, venta sin internet → reconexión → sincronización |

---

## 11. Impresión y hardware (Decisión pendiente)

- **Lector de códigos USB:** funciona como teclado, no requiere tecnología adicional.
- **Impresora térmica + cajón:** recomendación inicial: recibo en HTML de 80 mm + Chrome en modo kiosco con impresión silenciosa; el cajón se abre por la configuración del controlador de la impresora. Costo cero, pero **debe probarse con la impresora real** antes de cerrar.
- Alternativas si falla: impresión directa ESC/POS por WebUSB/Web Serial (solo navegadores Chromium) o un agente local de impresión (puede tener costo de licencia).

---

## 12. Riesgos del stack

| ID | Riesgo | Mitigación |
|---|---|---|
| R-P1-1 | Precios de nube tomados de fuentes secundarias | Confirmar en la calculadora oficial de Azure antes de contratar |
| R-P1-2 | La sincronización offline es el componente más delicado | Pruebas Playwright con red cortada desde el primer incremento del POS |
| R-P1-3 | Impresión silenciosa no funciona con el hardware elegido | Prueba de concepto con la impresora real antes de P10 |
| R-P1-4 | Dependencia de tres proveedores (Vercel, Azure, Supabase) | PostgreSQL estándar, Dockerfile mantenido, sin Supabase Auth ni servicios propietarios en la lógica de negocio |
| R-P1-7 | API automática de Supabase expuesta con datos del negocio | Desactivarla o bloquearla al crear el proyecto; verificar en la lista de chequeo de P10 |
| R-P1-5 | Datos personales (clientes) alojados fuera de Colombia | Verificar requisitos de la Ley 1581 de 2012 sobre transferencia internacional en P3 |
| R-P1-6 | App Service B1 sin ranuras de despliegue ni escalado automático | Aceptable en el MVP; subir de plan cuando haya clientes pagando |

---

## 13. Bloque para `03-registro-decisiones.md`

```markdown
## Decisiones aprobadas
| ADR | Título | Estado | Paso |
|---|---|---|---|
| ADR-000 | Mockup Figma Make solo como referencia de UX | Aprobada (2026-11-02) | Diagnóstico |
| ADR-001 | POS con offline de caja acotado (ventas de contado), preparado para ampliarse | Aprobada (2026-11-02) | P0 |
| ADR-002 | Backend .NET 10 LTS (ASP.NET Core) | Aprobada (2026-11-02) | P0 |
| ADR-003 | Alcance reducido del MVP: base multiempresa, productos/inventario, importación Excel, POS contado, caja, reportes básicos | Aprobada (2026-11-02) | P0 |
| ADR-004 | Frontend Angular 21 PWA + PrimeNG; IndexedDB (Dexie) para el POS offline; sin app nativa | Aprobada (2026-11-02) | P1 |
| ADR-005 | Base de datos PostgreSQL | Aprobada (2026-11-02) | P1 |
| ADR-006 | Hosting por etapas: demo Vercel Hobby + Supabase Free; producción Vercel Pro (o Angular desde backend) + Azure App Service B1 + Supabase Pro; Supabase solo como BD y Storage vía backend | Aprobada (2026-11-02) | P1 |
| ADR-007 | Autenticación con ASP.NET Core Identity y cookie HttpOnly en el mismo dominio | Aprobada (2026-11-02) | P1 |
| ADR-008 | Sin broker ni Redis en el MVP: BackgroundService + outbox en PostgreSQL, IMemoryCache | Aprobada (2026-11-02) | P1 |
| ADR-009 | Observabilidad Serilog + OpenTelemetry + Application Insights; pruebas xUnit/Testcontainers, Vitest, Playwright | Aprobada (2026-11-02) | P1 |

## Supuestos vigentes
- 1 a 2 cajas simultáneas por sucursal.
- "Algo moderno" = punto de venta web/tablet, no software POS tradicional.
- Escala, hardware, presupuesto y comercialización según P0 (sin confirmar).

## Decisiones pendientes
- Estrategia de aislamiento multi-tenant (P3).
- Método de impresión de recibos (prueba con hardware real).
- Situación fiscal de la ferretería (consultar con contador).
- Variante de producción del frontend (Vercel Pro o Angular servido desde el backend).
```

---

## Fuentes

- Soporte de .NET: [Microsoft — .NET Support Policy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)
- Spring Boot 4.0: [versionlog](https://versionlog.com/spring-boot/4.0/)
- Angular 21: [Ninja Squad — What's new in Angular 21.0](https://blog.ninja-squad.com/2025/11/20/what-is-new-angular-21.0), [SD Times](https://sdtimes.com/softwaredev/angular-v21-released-with-experimental-signal-forms/)
- PostgreSQL: [endoflife.date](https://endoflife.date/postgresql%20)
- Precios PostgreSQL gestionado: [Bytebase, oct. 2026](https://www.bytebase.com/blog/postgres-hosting-options-pricing-comparison/)
- Precios Azure App Service: [Cloud Hosting Picks, 2026](https://cloudhostingpicks.com/blog/azure-web-hosting-pricing/)
- Precios DigitalOcean: [Kuberns, ago. 2026](https://kuberns.com/blogs/digitalocean-pricing/)
- POS electrónico DIAN: [Siigo](https://www.siigo.com/blog/guia-pos-electronico), [DIAN](https://www.dian.gov.co/Prensa/Paginas/NG-Comunicado-de-prensa-009-22-01-2024.aspx)
- Vercel Hobby (uso no comercial): [Vercel](https://vercel.com/docs/accounts/plans/hobby)
- ASP.NET Core en Vercel: [Vercel](https://vercel.com/kb/guide/dot-net-asp-net-on-vercel-with-docker)
- Planes Supabase: [Supabase](https://supabase.com/pricing)
