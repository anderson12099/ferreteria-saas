**Fuente de verdad:** `03-registro-decisiones.md` (ADR-000 a ADR-064 + reglas RN). Este documento resume y enlaza; el detalle está en los documentos de cada paso. Revisión 2026-12-04: se incorpora CFG según ADR-064; el checklist global de aprobación sigue pendiente.
# P9 — Documento de arquitectura consolidado (puerta final)

**Proyecto:** Plataforma SaaS multiempresa para ferreterías — *Ferretería 20 de Julio* como primer cliente
**Fecha:** 2026-11-02 · **Estado:** Propuesta: **requiere tu aprobación para empezar a construir (P10)**
**Fuente de verdad:** `03-registro-decisiones.md` (ADR-000 a ADR-060 + reglas RN). Este documento resume y enlaza; el detalle está en los documentos de cada paso.

| Paso | Documento |
|---|---|
| Diagnóstico | `DIAGNOSTICO_TECNICO_INICIAL.md` |
| P1 Stack | `P1_STACK_TECNOLOGICO.md` |
| P2 Arquitectura y patrones | `P2_ARQUITECTURA_Y_PATRONES.md` |
| P3 Multiempresa y seguridad | `P3_MULTIEMPRESA_Y_SEGURIDAD.md` |
| P4 Datos: núcleo y catálogo | `P4_MODELO_DATOS_NUCLEO.md` |
| P5 Datos: comercial | `P5_MODELO_DATOS_COMERCIAL.md` |
| P6 Producción y centros de costos (esbozo) | `P6_PRODUCCION_Y_CENTROS_DE_COSTOS.md` |
| P7 Frontend y estructura | `P7_FRONTEND_Y_ESTRUCTURA.md` |
| P8 Infraestructura, pruebas, riesgos | `P8_INFRAESTRUCTURA_PRUEBAS_RIESGOS.md` |

> Equivalencias con los documentos que pedía el prompt multiagente: `ARCHITECTURE.md` = este documento · `DATABASE_DESIGN.md` = P4–P6 · `SECURITY_GUIDELINES.md` = P3 · `DEVELOPMENT_GUIDELINES.md` = P7 §5–9 · `TESTING_STRATEGY.md` = P8 §4 · `API_CONTRACTS.md` = OpenAPI generado + P2 §7 · `ADR/` = `03-registro-decisiones.md` · `PROJECT_ROADMAP.md` = §15 de este documento.

---

## 1. Visión técnica

Un **SaaS multiempresa** para ferreterías en Colombia, construido y operado por **una sola persona con apoyo de IA**, que empieza con la ferretería del propietario y está listo para vender a otras sin rediseñar.

**Principios que guiaron cada decisión:**
1. **Aislamiento estricto** entre ferreterías, con barreras redundantes.
2. **La caja nunca deja de vender**, aunque se caiga internet.
3. **Simplicidad operativa**: dos proveedores, un despliegue, sin servidores que administrar.
4. **Crecer sin rehacer**: fronteras de módulos y modelo de datos preparados para las fases 3 a 6.
5. **Nada se borra**: anulaciones, kárdex y auditoría inmutables.

**Alcance del MVP (ADR-003), meta de 1 a 3 meses:** base multiempresa, productos e inventario, importación Excel, POS de contado con offline, caja y reportes básicos. Sin facturación electrónica (fase 4).

---

## 2. Stack aprobado

| Capa | Tecnología | ADR |
|---|---|---|
| Backend | .NET 10 LTS · ASP.NET Core (Minimal APIs) · EF Core 10 + Npgsql · FluentValidation · Serilog | 002, 016 |
| Frontend | Angular 21 PWA (standalone, zoneless, signals) · PrimeNG con tokens propios · Dexie (IndexedDB) | 004, 047–049 |
| Base de datos | PostgreSQL en Supabase (RLS) · Supabase Storage | 005, 006 |
| Autenticación | ASP.NET Core Identity + cookie HttpOnly, mismo dominio · PIN del Administrador | 007, 023, 042 |
| Hosting | Vercel (frontend + API .NET en contenedor, `iad1`) · Supabase (East US) | 006 rev., 054, 055 |
| Segundo plano | Outbox en PostgreSQL · Supabase Cron (cada minuto) · Vercel Cron (diario) | 008 rev. |
| Observabilidad | Sentry · logs de Vercel · alertas de negocio desde la base | 009 rev., 059 |
| Correo / copias | Resend · Cloudflare R2 (copia semanal cifrada) | 057, 058 |
| Pruebas | xUnit + Testcontainers · NetArchTest · Vitest · Playwright · k6 | 009, 060 |
| CI/CD | GitHub (monorepo) + GitHub Actions | 050, 052, 056 |

**Descartados con justificación:** microservicios, Kubernetes, MediatR y AutoMapper (licencias comerciales, sin necesidad), EPPlus (licencia), NgRx, app móvil nativa, Supabase Auth y Data API, Azure (decisión del propietario en P8), backend en planes gratuitos para producción.

---

## 3. Comparaciones clave (resumen)

| Decisión | Elegido | Alternativas descartadas | Razón principal |
|---|---|---|---|
| Backend | .NET 10 | Java 25 + Spring Boot 4 | Lo dominas; filtros globales de EF Core; plazo corto |
| Frontend | Angular 21 | React 19, Blazor | Todo incluido y estructura uniforme para un solo desarrollador; PWA oficial |
| Base de datos | PostgreSQL | SQL Server, MySQL | RLS, `jsonb`, sin licencia, portable |
| Offline | Caja acotada (contado) | Offline completo, solo en línea | Cumple "la caja sigue vendiendo" sin el costo del offline completo |
| Aislamiento | Tablas compartidas + RLS | BD o esquema por empresa | Costo fijo, una migración, compatible con esquema por módulo |
| Arquitectura | Monolito modular | Microservicios, monolito sin módulos | Transacciones locales, operación simple, fronteras verificadas |
| Hosting | Vercel + Supabase | Azure + Supabase, VPS | Dos proveedores, sin servidores; ajustes de P8 §2.2 |

---

## 4. Arquitectura

```mermaid
flowchart TB
    subgraph Cliente["Navegador"]
        ANG["Angular 21 PWA<br/>features por módulo · signals · cliente OpenAPI"]
        OFF["POS offline<br/>Dexie: catálogo + cola de ventas"]
    end
    subgraph Vercel["Vercel"]
        API["ASP.NET Core .NET 10 · monolito modular"]
        subgraph Mods["Módulos (un proyecto c/u, internal por defecto)"]
            TEN["TEN"] --- CFG["CFG"] --- SEG["SEG"] --- INV["INV"] --- IMP["IMP"] --- POS["POS"] --- REP["REP"]
        end
        SK["SharedKernel: TenantContext, Result, AppDbContext"]
        API --> Mods --> SK
    end
    subgraph Supa["Supabase"]
        DB[("PostgreSQL · esquema por módulo · RLS por tenant_id")]
        ST[("Storage /{tenant_id}/...")]
    end
    ANG --> API
    OFF -- "sincronización por lotes idempotente" --> API
    SK --> DB
    API --> ST
```

- **Monolito modular** (ADR-010): módulos TEN, SEG, INV, IMP, POS (con caja y pagos), REP (ADR-011). Dependencias en un solo sentido, verificadas en CI.
- **CFG** (ADR-064) es dueño de la marca visual por empresa; TEN conserva la identidad legal y preferencias operativas. La primera entrega de CFG es logotipo y colores semánticos, sin aprobaciones de inventario ni roles configurables.
- **Dentro de cada módulo** (ADR-012): vertical slices; dominio rico solo en ventas, inventario y caja.
- **Datos** (ADR-013): un `AppDbContext`, un esquema PostgreSQL por módulo, entidades `internal`.
- **Comunicación** (ADR-014): contratos síncronos en la misma transacción; outbox para efectos posteriores; REP lee vistas SQL.
- **POS offline** (ADR-001, 015): ids generados en el equipo, lotes idempotentes y versionados, una transacción por venta, precio cobrado respetado.

---

## 5. Patrones

**Se usan:** inyección de dependencias, Strategy (medios de pago, definiciones de importación), Adapter para servicios externos (Storage, correo, facturador futuro), Outbox, DTO (records), Result + ProblemDetails, CQRS ligero (lecturas con proyecciones y vistas), State ligero (enum + transiciones validadas), métodos de fábrica en entidades.
**No se usan:** Repository genérico, Unit of Work propio, Specification, MediatR, event sourcing (ADR-016).

---

## 6. Multiempresa

- `tenant_id NOT NULL` en todas las tablas de negocio + **filtro global de EF Core** + **RLS** + **FK compuestas** (ADR-017).
- Empresa activa **solo desde la sesión** (claim `tid`); usuario global con membresías por empresa, roles y sucursales (ADR-018).
- Conexión con rol `app_runtime` sin `bypassrls`; pooler en modo transacción; `set_config('app.tenant_id', tid, true)` en cada transacción; Data API desactivada (ADR-019 rev.).
- Planes, suscripciones y módulos por empresa; empresa suspendida en solo lectura (ADR-021).
- Administración de plataforma con MFA y acceso de soporte temporal y auditado (ADR-022).
- **16 pruebas de aislamiento (T1–T16) bloqueantes en CI** (P3 §10).

---

## 7. Modelo de datos (MVP)

| Esquema | Tablas |
|---|---|
| `ten` | empresa, empresa_configuracion, plan, modulo, plan_modulo, suscripcion, empresa_modulo, sucursal, bodega |
| `cfg` | marca_empresa (logotipo y tokens de color por tenant; RLS) |
| `seg` | usuario (+ PIN del Administrador), membresia, permiso, rol, rol_permiso, membresia_rol, membresia_sucursal, acceso_soporte, auditoria |
| `inv` | unidad_medida, categoria, marca, producto_grupo, producto, precio_sucursal, codigo_barras, existencia, movimiento |
| `pos` | medio_pago, caja, sesion_caja, arqueo, venta, venta_linea, pago, devolucion |
| `imp` / `infra` | trabajo, fila / outbox |

**Reglas clave:** producto = SKU con grupo opcional para variantes (ADR-027); precio base + precio por sucursal, IVA incluido (ADR-028); código de barras con factor y venta por peso o medida (ADR-029); saldo por bodega + kárdex inmutable (ADR-030); costo promedio ponderado (ADR-031); una bodega por sucursal (ADR-035); venta con copia de precio, IVA y costo por línea (ADR-037); pagos mixtos, Efectivo y Daviplata (ADR-038); caja con consecutivo propio (ADR-039); sesión con apertura offline y cierre en línea (ADR-040); descuento y anulación con PIN del Administrador; devolución total para sesiones cerradas (ADR-042, 043).
**Fases 3–6:** clientes, compras, facturación, cotizaciones, producción y centros de costos esbozados con puntos de conexión; todos los cambios futuros son aditivos (ADR-036, 044–046).

---

## 8. Componentes del frontend

Shells: `app-shell` (administración), `pos-shell` (caja a pantalla completa con indicador de conexión y pendientes), `auth-layout`. Componentes globales: tabla de datos con filtros en servidor, campos de formulario, entrada de moneda y de cantidad decimal, selector de producto con escáner, diálogo de PIN del Administrador, confirmaciones, notificaciones, estados vacío/error/cargando, directiva `*siPermiso` y guardas por permiso y módulo. Pantallas del MVP por módulo: P7 §2.2.

---

## 9. Estructura de carpetas

Monorepo `ferreteria-saas/` con `src/` (API, SharedKernel, Migrations, Modules), `tests/` (arquitectura, aislamiento, módulos), `web/ferreteria-app/` (core, shared, layout, features por módulo, pos/offline), `docs/` (documentos 00–04 y P1–P9, decisiones, requerimientos, runbooks), `tools/` (copias, OpenAPI) y `.github/workflows/`. Árbol completo: P7 §3–4.

---

## 10. Seguridad

Contraseñas con Identity, bloqueo por intentos, **MFA obligatorio para el administrador de plataforma**; cookie HttpOnly/Secure/SameSite=Lax; antiforgery; limitación de tasa; CSP y encabezados; validación en cada request; Excel validado sin evaluar fórmulas y exportaciones protegidas contra inyección de fórmulas; archivos privados por empresa con URL firmada; auditoría solo de inserción; secretos fuera del repositorio; Ley 1581 con región EE. UU. y contrato de transmisión (ADR-020 a 026, 042).

**Roles por empresa:** **Administrador** (dueño: único que carga productos, cambia precios, modifica inventario, anula, devuelve y autoriza descuentos), **General** (vende y consulta), **Cajero** (vende y maneja su caja) — RN-SEG-002.

---

## 11. Pruebas

Unitarias de dominio · casos de cálculo compartidos C#/TypeScript · integración con PostgreSQL real · **aislamiento T1–T16** · arquitectura · contrato OpenAPI · Vitest · E2E Playwright de 9 flujos críticos (incluido vender sin internet) · pruebas de riesgo (concurrencia, reenvío de lotes, Excel malicioso) · carga con k6 antes del primer cliente externo. Cobertura ≥ 80 % en el dominio. Detalle: P8 §4.

---

## 12. Infraestructura

Demo USD 0 (Vercel Hobby + Supabase Free, datos ficticios) → producción ~USD 45/mes (Vercel Pro + Supabase Pro) desde el primer día de ventas reales. CI bloqueante, demo automática, producción por etiqueta con migraciones previas, copias diaria + semanal externa cifrada, monitoreo con Sentry y alertas de negocio. Detalle: P8 §1–3 y §5.

---

## 13. Riesgos principales

| ID | Riesgo | Mitigación |
|---|---|---|
| RG-01 | Plazo de 1 a 3 meses con un solo desarrollador | Plan de §15 con orden por valor; recortar pantallas, nunca pruebas de aislamiento |
| RG-05 | **El MVP no emite documentos electrónicos DIAN** | Consultar al contador **antes** de operar; leyenda en el recibo; FAC en la fase 4 |
| RG-04 | Errores en la sincronización offline | Idempotencia, pruebas de riesgo, alerta de pendientes |
| RG-09/10 | Supuestos técnicos de Vercel y Supabase sin probar | Pruebas de concepto en P10.1 con planes B |
| RG-02 | Dependencia de una persona | Documentación, CI, runbooks |

Matriz completa: P8 §6.

---

## 14. Decisiones pendientes

| # | Decisión | Cuándo | Responsable |
|---|---|---|---|
| 1 | **Situación fiscal**: ¿la ferretería está obligada a emitir documento electrónico? ¿Qué hacer mientras llega FAC? Validar también el cálculo de IVA y redondeo | **Antes de operar en producción** | Propietario + contador |
| 2 | Revisión legal Ley 1581 y contrato de transmisión | Antes del primer cliente externo | Propietario + abogado |
| 3 | Método de impresión de recibos con la impresora real | P10 | Prueba con hardware |
| 4 | Pruebas de concepto técnicas: .NET en Vercel (uno o dos proyectos, arranque en frío), Supabase Cron + pg_net, pooler en modo transacción con `app_runtime`, `pg_trgm`, EF Core con entidades `internal` en varios ensamblados | P10.1 | Construcción |
| 5 | Confirmar supuestos de escala, hardware y presupuesto (P0) | Antes de vender a terceros | Propietario |
| 6 | Modelo comercial y precios por plan | Antes de vender a terceros | Propietario (insumo: costos de P8 §5) |
| 7 | Producción de pintura: lotes, mezcla a la medida o ambas | Inicio de la fase 4 | Propietario |

---

## Contradicciones detectadas entre pasos y cómo quedan

| # | Contradicción | Resolución |
|---|---|---|
| 1 | `01-contexto-producto.md` dice medios de pago "efectivo, transferencia, tarjeta" | Prevalece **RN-POS-005**: efectivo y Daviplata en el MVP, ampliable. **Actualizar 01** |
| 2 | `01` ubica caja en la fase 4 y cotizaciones/clientes en otras fases | Prevalece **ADR-003**: caja entra al MVP; clientes en fase 3. **Actualizar 01** |
| 3 | P1 (§1, §5, §8) menciona Azure App Service, Application Insights y `BackgroundService` permanente | Prevalece **P8** (ADR-006, 008, 009 revisados). P1 lleva nota de revisión |
| 4 | P3 §5 decía "nunca modo transacción" e interceptor al abrir la conexión | Prevalece **ADR-019 revisado**: modo transacción + `set_config` local por transacción. P3 lleva nota |
| 5 | P7 menciona `deploy-api.yml` hacia Azure y reenvío a otro backend | Prevalece P8: despliegue solo a Vercel. Se ajusta al crear el repositorio (P10.1) |
| 6 | P1 recomienda PostgreSQL 18; Supabase puede ofrecer otra versión mayor | Desarrollo y pruebas usan **la misma versión mayor que Supabase**; no se usan funciones exclusivas de la 18 |
| 7 | ADR-021 cachea módulos 5 minutos; en Vercel cada instancia tiene su caché | Aceptado: cambios de plan o módulos pueden tardar hasta 5 min; la revocación de sesiones no depende de esa caché |
| 8 | Diagnóstico proponía documentos de gobierno separados | Cubiertos por P1–P9 (tabla de equivalencias al inicio) |

No se encontraron contradicciones entre las reglas de negocio confirmadas (RN-POS-001 a 006, RN-SEG-002) y el modelo de datos.

---

## 15. Plan de construcción del MVP (roadmap)

**Supuesto de esfuerzo:** un desarrollador **a tiempo completo** con apoyo de IA. A medio tiempo, el plan se acerca al doble y supera los 3 meses.

Con ADR-064, CFG (marca visual por empresa) es el primer módulo P11 después de terminar P10 y antes de INV. El Gantt actual no incluye este alcance ni estima su duración; debe recalcularse antes de tratar las 12 semanas como compromiso.

```mermaid
gantt
    dateFormat  YYYY-MM-DD
    axisFormat  %d-%b
    title MVP en 12 semanas (estimación)
    section Base técnica (P10)
    P10.1 Repo + pruebas de concepto      :a1, 2026-11-09, 7d
    P10.2 Migraciones + multiempresa + T1–T16 :a2, after a1, 7d
    P10.3-5 Auth, roles, errores, frontend base, CI, README :a3, after a2, 7d
    section Módulos (P11+)
    CFG marca visual por empresa (duración por estimar) :milestone, cfg0, after a3, 0d
    INV productos, precios, códigos, existencias, ajustes :b1, after cfg0, 14d
    IMP importación Excel                 :b2, after b1, 7d
    POS caja, sesión, venta, pagos, PIN, recibo :b3, after b2, 14d
    POS offline + sincronización          :b4, after b3, 7d
    POS anulación, devolución, cierre     :b5, after b4, 5d
    REP reportes básicos                  :b6, after b5, 5d
    section Salida
    Aceptación en la ferretería + carga + ajustes :c1, after b6, 7d
```

| Hito | Criterio de salida |
|---|---|
| **P10 terminado** | Repositorio ejecutable en local en < 10 min; demo desplegada; pruebas de concepto resueltas; T1–T16 en verde; inicio de sesión con roles |
| **Inventario listo** | Productos cargados por Excel con precios por sucursal y existencias iniciales |
| **POS en línea** | Venta completa con pago mixto, descuento con PIN y recibo impreso en la impresora real |
| **POS offline** | 9 flujos E2E en verde, incluido vender sin internet y sincronizar sin duplicados |
| **Salida a producción** | Aceptación en la ferretería, decisión fiscal tomada con el contador, Vercel Pro y Supabase Pro activos, copia externa probada |

Cada módulo sigue la plantilla P11+ de `04-secuencia-de-prompts.md`: primero historias de usuario, reglas y criterios de aceptación; tu aprobación; después la construcción en incrementos pequeños con pruebas.

---

## Checklist de aprobación (puerta final)

Marca cada punto. Con todos marcados empieza P10.

- [ ] **Stack** (§2): .NET 10, Angular 21 PWA, PostgreSQL en Supabase, Vercel, Sentry, Resend, R2.
- [ ] **Arquitectura** (§4–5): monolito modular, módulos del MVP, patrones usados y descartados.
- [ ] **Multiempresa y seguridad** (§6, §10): tablas compartidas + RLS, roles Administrador, General y Cajero.
- [ ] **Modelo de datos del MVP** (§7) y reglas RN-POS-001 a 006 y RN-SEG-002.
- [ ] **Offline de la caja** con sus límites (contado, cierre en línea, devoluciones en línea).
- [ ] **Infraestructura y costos** (§12): demo USD 0; producción ~USD 45/mes desde el primer día de ventas reales.
- [ ] **Estrategia de pruebas** (§11), con las pruebas de aislamiento como bloqueantes.
- [ ] **Riesgos** aceptados (§13), en especial el fiscal (RG-05).
- [ ] **Contradicciones** resueltas según la tabla anterior, incluida la actualización de `01-contexto-producto.md`.
- [ ] **Plan de 12 semanas** (§15) y su supuesto de dedicación.
- [ ] Proyecto nuevo `ferreteria-demo` creado en Supabase (East US), contraseña guardada en un gestor.
