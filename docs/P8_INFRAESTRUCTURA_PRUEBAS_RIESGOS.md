# P8 — Infraestructura, pruebas, costos y riesgos

**Proyecto:** Plataforma SaaS multiempresa para ferreterías
**Fecha:** 2026-11-02 · **Estado:** Aprobado (2026-11-02), con la revisión "solo Vercel + Supabase"
**Respeta:** ADR-000 a ADR-053. **Revisa:** ADR-006, ADR-008, ADR-009 y ADR-019 (sin Azure)

> Precios y límites verificados el 2026-11-02 (fuentes en §7). Lo que no se pudo verificar se marca como tal y se valida en la prueba de concepto de P10.1.

---

## 1. Decisiones

| Tema | Decisión |
|---|---|
| Proveedores | **Solo Vercel + Supabase** (decisión del propietario). Azure eliminado |
| Backend | ASP.NET Core .NET 10 en **contenedor sobre Vercel Functions** (Fluid compute: escala con el tráfico y se apaga sin uso) |
| Región | Vercel Functions en **`iad1` (Washington D.C.)**, que es el valor por defecto, y Supabase en **East US (North Virginia)**: quedan cerca entre sí; EE. UU. es país adecuado según la SIC (ADR-026) |
| Demo | Vercel Hobby + Supabase Free → **USD 0**. Solo datos ficticios |
| Producción | Vercel Pro + Supabase Pro → **~USD 45/mes**. Obligatorio al operar con ventas reales: Vercel Hobby es solo para uso no comercial |
| Trabajo en segundo plano | Outbox procesado **al final de cada petición** + **barrido cada minuto con Supabase Cron** llamando a un endpoint protegido; conciliación diaria con Vercel Cron |
| Conexión a la base | **Pooler de Supabase en modo transacción** + empresa activa fijada **dentro de cada transacción** (ADR-019 revisado) |
| Copia externa | `pg_dump` semanal cifrado desde GitHub Actions a **Cloudflare R2** (ADR-025) |
| Correo | **Resend**, capa gratuita (3.000 correos al mes) |
| Monitoreo | **Sentry** (errores y rendimiento, backend y frontend) + logs de Vercel + alertas de negocio desde la base |
| Pruebas | Pirámide: unitarias → integración con PostgreSQL real → aislamiento T1–T16 → E2E críticos (incluido sin internet) → carga antes de vender a terceros |

---

## 2. Infraestructura y despliegue

### 2.1 Topología

```mermaid
flowchart LR
    subgraph Ferreteria["Ferretería"]
        POS["Caja: Chrome PWA<br/>(IndexedDB)"]
        ADM["Administración:<br/>navegador"]
    end
    subgraph Vercel["Vercel (iad1)"]
        WEB["Angular estático (CDN)"]
        API["API .NET 10<br/>contenedor en Vercel Functions"]
        VC["Vercel Cron<br/>(diario)"]
        WEB -- "/api/*" --> API
        VC --> API
    end
    subgraph Supabase["Supabase (East US)"]
        POOL["Pooler<br/>modo transacción"]
        DB[("PostgreSQL<br/>app_runtime + RLS")]
        ST[("Storage privado")]
        SC["Supabase Cron<br/>(cada minuto)"]
        POOL --> DB
    end
    subgraph Externos["Servicios externos"]
        R2[("Cloudflare R2<br/>copias cifradas")]
        MAIL["Resend"]
        SEN["Sentry"]
    end
    GH["GitHub Actions"]
    POS & ADM -- HTTPS --> WEB
    API --> POOL
    API --> ST
    API --> MAIL
    API -. errores .-> SEN
    WEB -. errores .-> SEN
    SC -- "POST /api/interno/outbox<br/>(secreto)" --> API
    GH -- "migraciones (rol propietario)" --> DB
    GH -- "despliegue" --> Vercel
    GH -- "pg_dump semanal cifrado" --> R2
```

### 2.2 Ajustes de diseño por correr en Vercel Functions

| Limitación verificada | Ajuste | Afecta |
|---|---|---|
| Las instancias se detienen sin tráfico; `BackgroundService`, temporizadores y tareas sueltas mueren | (1) Al terminar una petición que genera eventos, se procesan sus mensajes del outbox antes de responder si son rápidos (alertas internas). (2) **Supabase Cron** (pg_cron + pg_net) llama cada minuto a `POST /api/interno/outbox`, protegido con un secreto, para reintentos y tareas lentas (correos). (3) Conciliación de inventario: **Vercel Cron diario** (el plan Hobby solo permite frecuencia diaria) | ADR-008 |
| Cuerpo de petición máximo ~4,5 MB | Excel: el navegador lo sube **directo a Supabase Storage** con una URL firmada; el backend lo procesa por partes (cada llamada procesa un bloque de filas y la pantalla muestra el avance). Sincronización POS: lotes de máximo 200 ventas | IMP, ADR-015 |
| Sin almacenamiento local persistente | Archivos solo en Supabase Storage (ya previsto) | — |
| Muchas instancias = muchas conexiones | **Pooler en modo transacción** (recomendado por Supabase para cargas serverless). Cada petición abre **una transacción explícita** y ejecuta `set_config('app.tenant_id', tid, true)`, que vale solo dentro de esa transacción: nunca se cruza el contexto entre empresas. Sin sentencias preparadas del lado del servidor (el pooler compartido no las admite) | ADR-019, prueba T8 |
| Caché en memoria por instancia | `IMemoryCache` sigue sirviendo, pero cada instancia tiene la suya: cambios de módulos o permisos pueden tardar hasta el vencimiento de la caché (5 min). La revocación de sesiones no depende de la caché (sello de seguridad) | ADR-021 |
| Arranque en frío de .NET | Afecta la primera petición tras un rato sin uso. La caja vende con su catálogo local, así que casi no lo nota; en pantallas administrativas puede notarse ocasionalmente. Mitigación: compilación optimizada para arranque (ReadyToRun) y medición en P10.1 | — |
| Logs con retención corta (1 h Hobby, 1 día Pro) | Errores y rendimiento en Sentry; eventos de negocio y auditoría en la base (ADR-024) | ADR-009 |

### 2.3 Ambientes

| | Local | Demo | Producción |
|---|---|---|---|
| Frontend + API | `ng serve` + `dotnet run` | Vercel Hobby (automático desde `main`; vista previa por PR) | **Vercel Pro** |
| Base de datos | PostgreSQL en Docker | Supabase Free `ferreteria-demo` (se pausa tras 1 semana sin uso; sin copias) | Supabase Pro (copias diarias de 7 días) |
| Datos | Semilla de prueba | **Ficticios** (ADR-053) | Reales |
| Correo | Capturado localmente | Resend gratis | Resend gratis |

> El proyecto actual "cuentas-claras" **no se usa**: se crea un proyecto nuevo y exclusivo en East US.

### 2.4 Pipeline

```mermaid
flowchart LR
    PR["Pull request"] --> CI["CI: compilar · formato · unitarias · integración (Testcontainers) · aislamiento T1–T16 · arquitectura · Vitest · migración · diferencia de OpenAPI"]
    CI -- "fusión a main" --> DEMO["Demo: migraciones → despliegue Vercel"]
    DEMO --> E2E["E2E Playwright contra demo"]
    TAG["Etiqueta vX.Y.Z (manual)"] --> BK["Verificar copia reciente"] --> MIG["Migraciones con rol propietario"] --> DEP["Despliegue Vercel producción"] --> SAL["/salud OK + prueba rápida"]
```

**Reglas:**
1. Migraciones antes del código, compatibles con la versión anterior (expandir y contraer, ADR-034).
2. Reversión: Vercel permite volver a una implementación anterior; la base de datos se corrige hacia adelante.
3. `/salud` comprueba la base de datos, que el rol no salte RLS (R-P3-2) y la versión.
4. Despliegues a producción fuera del horario de la ferretería; la PWA no recarga con una venta en curso.
5. Secretos solo en GitHub Secrets y en las variables de entorno de Vercel. El secreto del endpoint interno de outbox se guarda también en Supabase (Vault) para que lo use el cron.

### 2.5 Copias y recuperación (ADR-025)

| Elemento | Implementación |
|---|---|
| Diaria | Automática de Supabase Pro (7 días) |
| Semanal externa | GitHub Actions programado: `pg_dump` + copia del Storage → cifrado con clave pública (la privada la guarda el propietario, **fuera de GitHub**) → Cloudflare R2, 8 semanas |
| Alerta | Falla del flujo → correo de GitHub + alerta |
| Simulacro trimestral | Restaurar la copia externa en una base temporal + restaurar una empresa (runbook) |

---

## 3. Monitoreo y alertas

| Señal | Fuente | Alerta |
|---|---|---|
| Errores del backend y del frontend | Sentry | Error nuevo o pico de errores |
| Latencia de `/api/pos/*` | Sentry (rendimiento) | p95 > 800 ms durante 10 min |
| Disponibilidad | Monitor externo sobre `/salud` (servicio gratuito, se elige en P10) | 2 fallas seguidas |
| **Cajas con ventas sin sincronizar** | Latido de cada caja en la base | > 4 h con pendientes estando en línea |
| **Cola del outbox** | Consulta en la base | > 100 pendientes o un mensaje con > 5 intentos |
| **Barrido de Supabase Cron detenido** | Marca de última ejecución en la base | Sin ejecutar en 10 min |
| Ventas sin stock (RN-POS-001) | Outbox `POS.VentaSinStock` | Aviso al Administrador de la empresa |
| Conciliación de inventario | Vercel Cron diario | Cualquier diferencia |
| Copia semanal | GitHub Actions | Falla |
| Disco de la base | Supabase | > 80 % del incluido (8 GB en Pro) |
| Inicios de sesión fallidos | Auditoría | Picos por IP o usuario |

- Sentry gratis: 5.000 errores al mes y 1 usuario; suficiente para el MVP. Se configura para **no enviar datos personales** (cuerpos de peticiones, cookies).
- Logs estructurados (Serilog) a la salida estándar, que Vercel captura; con empresa, usuario, caja y correlación. Retención corta: lo que debe durar va a la base o a Sentry.

---

## 4. Estrategia de pruebas

### 4.1 Niveles

```mermaid
flowchart TB
    E2E["E2E Playwright · flujos críticos, incluido sin internet<br/>(pocas, lentas, en cada fusión a main)"]
    INT["Integración · API + PostgreSQL real (Testcontainers)<br/>aislamiento T1–T16 · concurrencia · importación Excel"]
    UNI["Unitarias · dominio .NET (xUnit) + cálculos y cola offline (Vitest)<br/>(muchas, rápidas, en cada PR)"]
    ARQ["Arquitectura · dependencias entre módulos, RLS en todas las tablas, endpoints con política"]
    E2E --- INT --- UNI
    ARQ -.- INT
```

| Nivel | Qué cubre | Herramienta | Cuándo |
|---|---|---|---|
| Unitarias de dominio | IVA por línea, prorrateo del descuento, totales, arqueo, reglas de stock, transiciones de estado (venta, sesión, importación) | xUnit | Cada PR |
| Casos de cálculo compartidos | **El mismo archivo de casos** (JSON) se ejecuta en C# y en TypeScript: caja y servidor calculan igual (R-P5-1) | xUnit + Vitest | Cada PR |
| Integración | Endpoints con base de datos real, migraciones desde cero, vistas de REP | xUnit + Testcontainers (PostgreSQL de la **misma versión mayor que Supabase**) | Cada PR |
| **Aislamiento multiempresa** | T1–T16 de P3, con el rol `app_runtime` | xUnit + Testcontainers | **Cada PR, bloqueante** |
| Arquitectura | Sin ciclos entre módulos, sin `IgnoreQueryFilters` fuera de TEN, toda tabla con `tenant_id` tiene RLS, todo endpoint con política | NetArchTest + consultas al catálogo de PostgreSQL | Cada PR |
| Contrato de API | Cambios del OpenAPI revisados; cliente regenerado sin diferencias | Herramienta de diferencias de OpenAPI | Cada PR |
| Frontend | Servicios con signals, cola offline, sincronizador (reintentos, idempotencia) | Vitest | Cada PR |
| E2E | Flujos de §4.2 | Playwright | Cada fusión a `main` (contra demo) |
| Carga | §4.4 (incluye medir arranque en frío y consumo de Vercel) | k6 | Antes del primer cliente externo y antes de cada salto de escala |
| Aceptación | Prueba en la ferretería real con el ambiente demo | Lista de chequeo manual | Antes de producción |

### 4.2 Flujos E2E críticos (MVP)

1. Iniciar sesión → elegir empresa → la sucursal correcta.
2. Crear producto con precio base y precio por sucursal → buscarlo en la caja con escáner y por nombre.
3. Importar Excel: plantilla → errores → corrección → confirmación → resumen.
4. Abrir caja → vender (unidad y peso) → pago mixto efectivo + Daviplata → recibo.
5. **Sin internet:** abrir caja offline → vender → intentar vender un producto con stock local 0 (bloqueado) → reconectar → sincronización → ventas en el servidor sin duplicados.
6. Descuento con PIN del Administrador (en línea y sin internet); PIN incorrecto 3 veces → bloqueo.
7. Anular en la sesión abierta → inventario devuelto. Devolución total de una venta de sesión cerrada.
8. Cierre de caja: bloqueado con pendientes; arqueo con diferencia → observación obligatoria.
9. Rol General y Cajero: no ven ni ejecutan acciones de Administrador (botones ocultos **y** API responde 403).

### 4.3 Pruebas específicas de riesgo

| Riesgo | Prueba |
|---|---|
| Dos cajas venden la última unidad **en línea** | Peticiones concurrentes: solo una se aprueba (RN-POS-001) |
| Dos cajas venden la última unidad **offline** | Ambas se sincronizan; la segunda queda `sin_stock` con alerta |
| Lote reenviado o cortado a mitad | Reenviar el mismo lote 3 veces → mismas ventas, mismos movimientos (UQ) |
| Caja con versión vieja tras un despliegue | Lote con `version_esquema` anterior aceptado; dos versiones atrás → rechazo claro y conservado en la caja |
| Archivo Excel malicioso | Extensión falsa, ZIP bomba, fórmulas, 50.000 filas, celdas con `=CMD…` → rechazos controlados, sin evaluar fórmulas |
| Consecutivo repetido | Registro de un equipo nuevo para la misma caja → número inicial correcto |
| Sesión vencida sin internet | La caja sigue vendiendo; pide iniciar sesión antes de sincronizar |
| Restauración | Simulacro trimestral (§2.4) |

### 4.4 Carga (antes de vender a terceros)

| Escenario | Volumen simulado | Objetivo |
|---|---|---|
| Operación normal del año 3 | 50 empresas, 150 cajas, 1 venta por caja cada 2 minutos | p95 de registrar venta < 300 ms; 0 errores |
| Reconexión masiva | 30 cajas sincronizan 200 ventas cada una al mismo tiempo | Todo sincronizado en < 5 minutos, sin duplicados |
| Búsqueda en la caja | 50.000 productos por empresa | p95 de búsqueda < 200 ms |
| Importación | Archivo de 20.000 filas | Previsualización < 60 s, sin bloquear las ventas |

### 4.5 Metas de calidad

- **Cobertura:** ≥ 80 % en el dominio de POS, INV y cálculos compartidos. No hay meta global: la cobertura de código trivial no aporta.
- **Bloqueantes en CI:** pruebas unitarias, integración, **aislamiento T1–T16**, arquitectura, formato y migración aplicable desde cero.
- Los *quality gates* del prompt multiagente (Gate 3 a 6) se mapean así: Gate 3 = CI verde; Gate 4 = E2E en demo; Gate 5 = sin hallazgos críticos o altos de seguridad abiertos; Gate 6 = aceptación en la ferretería.

---

## 5. Costos mensuales por escenario (USD, verificados)

| Componente | Demo | Producción MVP (1 ferretería) | Año 1 (≤ 5 empresas) | Año 3 (≤ 50 empresas) |
|---|---|---|---|---|
| Vercel | Hobby $0 | Pro $20 | Pro $20 | Pro $20 + consumo sobre lo incluido (**por verificar** con uso real) |
| Supabase | Free $0 | Pro $25 (incluye Micro 1 GB) | Pro $25 + Small $5 adicional = $30 | Pro $25 + Medium $50 adicional = $75, + disco ≈ $2 |
| Sentry | $0 | $0 | $0 | $0–29 (Team si se superan 5.000 errores o 1 usuario) |
| Cloudflare R2 | — | $0 (≤ 10 GB) | $0 | ≈ $0,15–0,30 |
| Resend | $0 | $0 | $0 | $0–20 |
| GitHub Actions | $0 | $0 (≤ 2.000 min) | $0 | $0 |
| **Total aproximado** | **$0** | **~$45** | **~$50** | **~$97–146 + consumo de Vercel** |
| Por empresa | — | $45 | ~$10 | **~$2–3** + consumo de Vercel |

**Notas:** el consumo de funciones de Vercel en Pro depende del tráfico real (CPU activa, memoria e invocaciones); se medirá en la demo y en el primer mes de producción antes de proyectar precios. Antes de fijar la tarifa comercial faltan dominio, soporte, el proveedor de facturación electrónica (fase 4) y tu tiempo.

---

## 6. Matriz de riesgos técnicos

Probabilidad e impacto: **A** alta, **M** media, **B** baja.

| ID | Riesgo | Prob. | Impacto | Mitigación | Origen |
|---|---|---|---|---|---|
| RG-01 | **Plazo de 1 a 3 meses** con un solo desarrollador | A | A | Alcance mínimo (ADR-003); construir por valor (P9) | P0 |
| RG-02 | **Dependencia de una sola persona** | M | A | Documentación P1–P9, README ejecutable, runbooks, CI | P0 |
| RG-03 | Fuga de datos entre ferreterías | B | A | Filtro + RLS + FK compuestas + T1–T16 bloqueantes | P3 |
| RG-04 | Sincronización offline con errores | M | A | Idempotencia, transacción por venta, pruebas §4.3, alerta de pendientes | P2 |
| RG-05 | **Incumplimiento fiscal**: el MVP no emite documentos electrónicos DIAN | A | A | Leyenda en el recibo; consultar al contador **antes** de operar; FAC en la fase 4 | P0 |
| RG-06 | Pérdida de datos | B | A | Copias diaria + semanal externa + simulacros | P3/P8 |
| RG-07 | Ley 1581 al vender a terceros | M | M | Revisión legal y contrato de transmisión antes del primer cliente | P3 |
| RG-08 | Impresión silenciosa no funciona con la impresora real | M | M | Prueba de concepto con el hardware en P10 | P1 |
| RG-09 | **.NET en Vercel Functions** con limitaciones no previstas (arranque en frío, límites, costos de consumo) | M | M | Prueba de concepto en P10.1; el backend es un contenedor estándar: puede moverse a otro proveedor sin cambiar código | P8 |
| RG-10 | Supabase Cron/pg_net, pooler con rol propio o `pg_trgm` no funcionan como se espera | B | M | Prueba de concepto en P10.1 con planes B (GitHub Actions como barrido; búsqueda por prefijo) | P3/P4/P8 |
| RG-11 | Crecimiento del alcance antes del MVP | A | M | Registro de decisiones; todo lo nuevo pasa por ADR y fase | — |
| RG-12 | Robo o pérdida del equipo de la caja | B | M | Solo catálogo y pendientes en el equipo; desactivar caja; PIN con hash lento | P3/P5 |
| RG-13 | Retención corta de logs dificulta investigar incidentes | M | B | Errores en Sentry; auditoría y eventos en la base; *Futuro:* Log Drains de Vercel Pro | P8 |
| RG-14 | Datos reales en la demo (sin copias) | M | M | Aviso de ambiente demo; datos ficticios | P7 |
| RG-15 | Operar con ventas reales en Vercel Hobby (incumple sus términos) | M | M | Pasar a Pro el día que empiece la operación real (ADR-055) | P8 |

---

## 7. Fuentes

- Vercel Hobby (no comercial) y Pro (USD 20 por asiento): [Vercel Docs](https://vercel.com/docs/accounts/plans/hobby)
- ASP.NET Core en Vercel con Docker (Fluid compute, límites): [Vercel KB](https://vercel.com/kb/guide/dot-net-asp-net-on-vercel-with-docker)
- Región por defecto `iad1` y límites de regiones por plan: [Vercel Docs](https://vercel.com/docs/functions/regions)
- Vercel Cron (Hobby diario, Pro por minuto): [Crontap, jun. 2026](https://crontap.com/blog/vercel-cron-hourly-limit-and-how-to-beat-it)
- Supabase cómputo, disco y salida: [Supabase Pricing](https://supabase.com/docs/pricing)
- Supabase conexiones y modo transacción: [Supabase Docs](https://supabase.com/docs/guides/database/connecting/connecting-to-postgres)
- Proyectos gratuitos de Supabase: [Supabase Billing FAQ](https://supabase.com/docs/guides/platform/billing-faq)
- Sentry plan gratuito: [CostBench, oct. 2026](https://costbench.com/software/developer-tools/sentry/free-plan/)
- GitHub Actions: [CI/CD Calculator, ago. 2026](https://cicdcalculator.com/github-actions-free-tier)
- Cloudflare R2: [Cloudflare Docs](https://60eb615a.previews.developers.cloudflare.com/r2/pricing/index.md)
- Resend: [Resend Pricing](https://resend.com/pricing.md)

---

## 8. Decisiones registradas

ADR-054 a ADR-060 aprobadas y ADR-006, ADR-008, ADR-009 y ADR-019 revisadas: ver `03-registro-decisiones.md`.
