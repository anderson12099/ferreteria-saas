# P7 — Frontend y estructura del proyecto

**Proyecto:** Plataforma SaaS multiempresa para ferreterías
**Fecha:** 2026-11-02 · **Estado:** Propuesta (requiere aprobación)
**Respeta:** ADR-000 a ADR-043 (en especial ADR-004 Angular 21 PWA + PrimeNG, ADR-010 a ADR-016 arquitectura, ADR-020 permisos)


> **Revisión 2026-11-02 (P8):** sin Azure. En producción, frontend y API corren en Vercel (Pro); `vercel.json` define el reenvío o el proyecto de la API según lo que se valide en P10.1. Donde se mencione Azure B1, prevalece P8.
---

## 1. Recomendación

| Tema | Decisión propuesta |
|---|---|
| Organización del frontend | **Una carpeta por módulo de negocio**, igual que el backend (TEN, SEG, CFG, INV, IMP, POS, REP, plataforma), con rutas cargadas bajo demanda |
| Componentes | **Standalone** y **zoneless** (comportamiento por defecto de Angular 21) |
| Estado | **Signals de Angular** en servicios por funcionalidad. **Sin NgRx**: para una sola persona y este tamaño agrega ceremonia sin resolver un problema real |
| Acceso a la API | **Cliente TypeScript generado desde OpenAPI** (tipos idénticos al backend) + interceptores |
| Diseño visual | **Sistema visual nuevo** (ADR-000) sobre PrimeNG con **tokens de diseño** propios; CFG puede personalizar por empresa solo los tokens de marca aprobados (ADR-064) |
| POS | Layout propio a pantalla completa, pensado para **tableta táctil y teclado**, con servicios offline separados |
| Repositorio | **Monorepo** en GitHub: backend, frontend, documentación y CI juntos |
| Git | **Trunk-based**: `main` protegida + ramas cortas + pull request con CI obligatorio, aun trabajando solo |
| Ambientes | **Local** (Docker) → **Demo** (Vercel Hobby + Supabase Free) → **Producción** (ADR-006) |

---

## 2. Arquitectura de componentes

```mermaid
flowchart TD
    subgraph Pantalla["Pantalla (página de una funcionalidad)"]
        PG["Componente página<br/>ej. productos-lista"]
        PC["Componentes de presentación<br/>reciben datos, emiten eventos"]
        PG --> PC
    end
    PG --> FS["Servicio de la funcionalidad<br/>(estado con signals: lista, filtros, cargando, error)"]
    FS --> API["Cliente API generado (OpenAPI)"]
    API --> HTTP["HttpClient + interceptores<br/>credenciales · XSRF · correlación · errores"]
    HTTP --> BE["Backend .NET /api/*"]

    subgraph POSoff["Solo POS"]
        CAT["CatalogoLocal (Dexie)"]
        COLA["ColaVentas (Dexie)"]
        SYNC["SincronizadorService<br/>reintentos con espera creciente"]
        RED["EstadoRed (online/offline)"]
    end
    FS -. "pantallas del POS" .-> CAT & COLA
    SYNC --> API
```

**Reglas:**
1. **Páginas** (contenedores): obtienen datos del servicio de su funcionalidad y coordinan.
2. **Componentes de presentación**: sin acceso a la API, solo entradas y salidas. Son reutilizables y fáciles de probar.
3. **Servicios de funcionalidad**: guardan el estado en signals y llaman al cliente generado. Un servicio por funcionalidad, no un "servicio dios" por módulo.
4. **Un módulo no importa nada de la carpeta de otro módulo.** Lo compartido va en `shared/` o `core/`. Se verifica con reglas de lint de importaciones.
5. **Los permisos en pantalla son comodidad**: ocultan botones y rutas, pero la seguridad real está en el backend (ADR-020).

### 2.1 Componentes globales (`shared/` y `layout/`)

| Componente | Uso |
|---|---|
| `app-shell` | Layout de la parte administrativa: barra lateral por módulos habilitados (ADR-021), barra superior con empresa, sucursal activa y usuario |
| `pos-shell` | Layout del POS a pantalla completa: indicador de conexión y de **ventas pendientes de sincronizar**, caja y sesión activas |
| `auth-layout` | Inicio de sesión, selección de empresa, recuperación de contraseña |
| `tabla-datos` | Envoltorio de la tabla de PrimeNG con paginación, orden y filtros **en el servidor**, estado vacío y exportación |
| `campo-formulario` | Etiqueta, ayuda y errores de validación uniformes (Reactive Forms) |
| `input-moneda` | Pesos colombianos sin decimales, separador de miles |
| `input-cantidad` | Decimales solo si la unidad del producto lo permite (ADR-029) |
| `selector-producto` | Búsqueda por nombre (tolerante a errores, P4) o código; acepta lector de código de barras |
| `selector-sucursal` | Limitado a las sucursales de la membresía (ADR-018) |
| `escucha-escaner` | Detecta la entrada rápida del lector USB (que actúa como teclado) y la distingue de la escritura humana |
| `dialogo-confirmacion` | Acciones destructivas o irreversibles |
| `dialogo-pin-admin` | Autorización con PIN del Administrador para descuentos, anulaciones y devoluciones (ADR-042) |
| `notificaciones` | Avisos (toast) de éxito y error, con mensajes en español claro |
| `estado-vacio`, `estado-error`, `cargando` | Estados uniformes en todas las pantallas |
| `*siPermiso` (directiva) y `requierePermiso`, `requiereModulo` (guardas de ruta) | Mostrar u ocultar según permisos y módulos |
| `kpi-tarjeta`, `grafico` | Tablero y reportes |

### 2.2 Pantallas del MVP por módulo

Los flujos del mockup sirven como lista de verificación (ADR-000).

| Módulo | Pantallas |
|---|---|
| Autenticación | Iniciar sesión · Elegir empresa · Recuperar contraseña · Restablecer contraseña · Configurar PIN (Administrador) |
| TEN | Datos de la empresa · Sucursales (con su bodega) · Configuración (recibo, IVA) |
| CFG | Marca de empresa: logotipo y colores primario/secundario; previsualizar, guardar y restaurar valores predeterminados |
| SEG | Usuarios y membresías · Roles y permisos · Auditoría |
| INV | Productos (lista, crear, editar) · Precios por sucursal · Códigos de barras · Categorías y marcas · Existencias por sucursal · Kárdex de un producto · Ajuste de inventario |
| IMP | Descargar plantilla → Cargar → Previsualizar y corregir → Confirmar → Resumen |
| POS | Registrar caja en el equipo · Abrir sesión · **Vender** (búsqueda/escáner, carrito, descuento con PIN, cobro con pago mixto, recibo) · Ventas de la sesión · Anular · Devolución total · Cerrar caja (arqueo) · Pendientes de sincronizar |
| REP | Tablero del día · Ventas por período, sucursal, vendedor y medio de pago · Productos más vendidos y margen · Stock bajo · Ventas sin stock · Descuentos, anulaciones y devoluciones · Diferencias de caja |
| Plataforma | Empresas · Planes y suscripciones · Módulos por empresa · Accesos de soporte |

### 2.3 Diseño visual

- **Sistema nuevo**, no el del mockup (ADR-000). Tema de PrimeNG configurado con **tokens propios**: colores, tipografía, espaciado, radios. Modo claro por defecto; el oscuro es opcional.
- CFG aplica los colores personalizados de la empresa activa solo después de autenticación y selección de empresa. Antes se muestra la marca base del SaaS; los datos se obtienen del endpoint de CFG y no de almacenamiento local no verificado.
- **POS:** botones y objetivos táctiles grandes, alto contraste, todo operable con teclado (atajos para cobrar, buscar y cancelar), sin animaciones decorativas.
- **Parte administrativa:** pensada primero para escritorio, adaptable a tableta. El celular sirve para consultas.
- **Accesibilidad:** contraste AA, foco visible, etiquetas en todos los campos.
- El diseño de pantallas se hará antes de construir cada módulo (P11+).

---

## 3. Estructura del repositorio

```
ferreteria-saas/
├── .github/
│   ├── workflows/
│   │   ├── ci.yml                    # compila, prueba, revisa migraciones (backend + frontend)
│   │   ├── deploy-api.yml            # migraciones + despliegue a Azure (producción)
│   │   └── deploy-web.yml            # (si Vercel no se conecta directo al repositorio)
│   └── pull_request_template.md      # checklist: pruebas, migración, ADR afectado
├── docs/
│   ├── 00-instrucciones-proyecto-arquitecto-saas.md
│   ├── 01-contexto-producto.md
│   ├── 02-convenciones-documentacion.md
│   ├── 03-registro-decisiones.md
│   ├── 04-secuencia-de-prompts.md
│   ├── architecture/                 # P1, P2, documento consolidado P9
│   ├── security/                     # P3
│   ├── database/                     # P4, P5, P6 + diagramas
│   ├── decisions/                    # ADR-nnn-titulo.md (cuando haya más de 10, ver diagnóstico §13.4)
│   ├── requirements/                 # HU, RF y RN por módulo (P11+)
│   ├── testing/                      # estrategia (P8)
│   └── runbooks/                     # copias, restauración por empresa, despliegue, incidentes
├── src/                              # backend .NET 10 (P2 §4.3)
│   ├── Ferreteria.Api/
│   ├── Ferreteria.SharedKernel/
│   ├── Ferreteria.Migrations/
│   └── Modules/
│       ├── Ferreteria.Modules.Tenancy/
│       ├── Ferreteria.Modules.Seguridad/
│       ├── Ferreteria.Modules.Inventario/
│       ├── Ferreteria.Modules.Importacion/
│       ├── Ferreteria.Modules.Pos/
│       └── Ferreteria.Modules.Reportes/   # la administración de plataforma vive en Tenancy (TEN), ADR-011
├── tests/
│   ├── Ferreteria.ArchitectureTests/
│   ├── Ferreteria.IsolationTests/    # pruebas T1–T16 de P3
│   └── Ferreteria.Modules.*.Tests/
├── web/
│   └── ferreteria-app/               # Angular 21 (detalle en §4)
├── tools/
│   ├── backup/                       # pg_dump semanal cifrado (ADR-025)
│   └── openapi/                      # generación del cliente TypeScript
├── docker-compose.yml                # PostgreSQL local + API
├── Directory.Build.props             # versión de .NET, analizadores, warnings como errores
├── .editorconfig
├── .gitignore                        # incluye .env*, secretos, node_modules, bin, obj
├── .env.example                      # variables necesarias, sin valores reales
├── CHANGELOG.md
└── README.md                         # cómo ejecutar todo localmente en menos de 10 minutos
```

> **Nota sobre el prompt multiagente:** proponía una carpeta `agents/` con perfiles. No se incluye: los roles revisores se aplican en el proceso de trabajo (diagnóstico §13.3), no son código del producto.

---

## 4. Estructura del frontend

```
web/ferreteria-app/
├── src/
│   ├── app/
│   │   ├── core/                     # se carga una vez
│   │   │   ├── auth/                 # sesión, usuario actual, empresa activa, permisos (signals)
│   │   │   ├── http/                 # interceptores: credenciales, XSRF, correlación, errores
│   │   │   ├── api/                  # cliente generado desde OpenAPI (no se edita a mano)
│   │   │   ├── errores/              # ErrorHandler global + mapa de códigos → mensajes en español
│   │   │   ├── guards/               # requierePermiso, requiereModulo, requiereEmpresa
│   │   │   └── config/               # configuración en tiempo de ejecución
│   │   ├── shared/
│   │   │   ├── ui/                   # componentes globales (§2.1)
│   │   │   ├── directivas/           # *siPermiso, escucha-escaner
│   │   │   ├── pipes/                # moneda COP, cantidad, fecha local
│   │   │   └── utils/                # cálculo de IVA y descuento (mismo algoritmo que el backend, R-P5-1)
│   │   ├── layout/                   # app-shell, pos-shell, auth-layout
│   │   ├── features/
│   │   │   ├── auth/
│   │   │   ├── empresa/              # TEN
│   │   │   ├── seguridad/            # SEG
│   │   │   ├── inventario/           # INV
│   │   │   │   ├── productos/        # pagina-lista, pagina-detalle, formulario, servicio
│   │   │   │   ├── precios/
│   │   │   │   ├── existencias/
│   │   │   │   ├── kardex/
│   │   │   │   └── ajustes/
│   │   │   ├── importacion/          # IMP
│   │   │   ├── pos/                  # POS
│   │   │   │   ├── venta/
│   │   │   │   ├── sesion/
│   │   │   │   ├── devoluciones/
│   │   │   │   └── offline/          # catalogo-local, cola-ventas, sincronizador, estado-red (Dexie)
│   │   │   ├── reportes/             # REP
│   │   │   └── plataforma/           # administración global (PlatformAdmin); en el backend la atiende TEN
│   │   ├── app.routes.ts             # rutas por módulo con carga diferida
│   │   └── app.config.ts
│   ├── styles/                       # tokens de diseño, tema PrimeNG, estilos base
│   └── environments/
├── ngsw-config.json                  # service worker: qué se guarda para funcionar sin internet
├── vercel.json                       # reenvío de /api/* al backend (ADR-006)
└── package.json
```

---

## 5. Convenciones de código

| Ámbito | Convención |
|---|---|
| Idioma | **Dominio en español** (`Producto`, `Venta`, `SesionCaja`), igual que la base de datos y el lenguaje del negocio. **Términos técnicos en inglés** donde son estándar (`Handler`, `Endpoint`, `Validator`, `Service`) |
| C# | Guía oficial de .NET: `PascalCase` en tipos y miembros, `camelCase` en variables, `_campo` en privados. Nullable habilitado, analizadores con warnings como errores. Una funcionalidad por carpeta: `RegistrarVenta/RegistrarVentaEndpoint.cs`, `…Handler.cs`, `…Validator.cs`, `…Request.cs` |
| Angular | Guía de estilo oficial de Angular 21 y nombres de archivo en `kebab-case` que genera el CLI. Prefijo de selector `app-`. Un componente por archivo |
| API | Rutas en plural y en español bajo el prefijo del módulo: `/api/inv/productos`, `/api/pos/ventas/sincronizar`. Códigos de error estables `MODULO.CODIGO` (P2 §7) |
| Base de datos | P4 §2 (ADR-033) |
| Commits | **Conventional Commits** en español: `feat(pos): cobro con pago mixto`, `fix(inv): ...`, `docs(adr): ...` |
| Formato | `dotnet format` y Prettier + ESLint, verificados en CI |

---

## 6. Configuración y variables de entorno

| Variable (backend) | Uso | Dónde vive |
|---|---|---|
| `ConnectionStrings__App` | Conexión con el rol `app_runtime` (ADR-019) | Configuración del App Service / `.env` local |
| `ConnectionStrings__Migraciones` | Rol propietario, solo para migraciones | Secreto de GitHub Actions |
| `Storage__Url`, `Storage__Clave`, `Storage__Bucket` | Supabase Storage | Configuración del App Service |
| `Correo__*` | Envío de correos (recuperación de contraseña) | Configuración del App Service |
| `ApplicationInsights__ConnectionString` | Observabilidad (ADR-009) | Configuración del App Service |
| `App__Ambiente` | `Local`, `Demo`, `Produccion` | Configuración |

- El **frontend no tiene secretos**: usa rutas relativas (`/api`) y Vercel reenvía al backend.
- `.env.example` documenta las variables **sin valores reales**. Ningún `.env` entra al repositorio.
- Al arrancar, el backend **valida que exista toda la configuración obligatoria** y que el rol de base de datos no salte RLS (R-P3-2). Si falta algo, no arranca.

---

## 7. Errores, logs y versionado

| Tema | Backend | Frontend |
|---|---|---|
| Errores esperados | `Result` → `ProblemDetails` con código estable (P2 §7) | El interceptor convierte el código en un mensaje en español; los errores de validación se muestran en cada campo |
| Errores inesperados | Middleware global: registra con el id de correlación y responde 500 sin detalles internos | `ErrorHandler` global: mensaje amable + envío del error al backend (endpoint con límite de tasa) |
| Sin conexión | — | Las pantallas administrativas avisan que no hay conexión; el POS sigue vendiendo (ADR-001) |
| Logs | Serilog + Application Insights, con empresa, usuario, caja e id de correlación (ADR-009) | Id de correlación enviado en cada petición (`X-Correlation-Id`) |
| Versión de la aplicación | SemVer (`1.4.2`), una sola versión para backend y frontend, con etiqueta `vX.Y.Z` en Git | La caja muestra su versión y la envía al sincronizar (ADR-015) |
| Versión de la API | Sin `/v1` en las rutas: backend y frontend se despliegan juntos. **Excepción:** el lote de sincronización lleva `version_esquema` y se acepta la actual y la anterior | Al detectar una versión nueva, la PWA pide recargar **solo si no hay una venta en curso** |

---

## 8. Estrategia Git y ambientes

```mermaid
flowchart LR
    R["rama corta<br/>feat/pos-cobro"] -- "pull request + CI verde" --> M["main (protegida)"]
    M -- "despliegue automático" --> D["Demo<br/>Vercel Hobby + Supabase Free"]
    M -- "etiqueta vX.Y.Z (manual)" --> P["Producción<br/>Vercel Pro o backend + Azure B1 + Supabase Pro"]
    R -. "vista previa por PR" .-> V["Vercel Preview"]
```

| Ambiente | Para qué | Datos |
|---|---|---|
| **Local** | Desarrollo diario | `docker compose`: PostgreSQL 18 con datos de prueba sembrados |
| **Demo** | Mostrar avances y probar en la ferretería antes de producción | Datos ficticios o una copia anonimizada. **Nunca datos reales en Supabase Free** (no tiene copias, ADR-006) |
| **Producción** | Uso real | Datos reales, copias según ADR-025 |

- `main` siempre desplegable. Cada pull request debe pasar compilación, pruebas (incluidas las de aislamiento T1–T16) y la revisión del script de migración.
- **Producción solo con una etiqueta manual**, nunca de forma automática al fusionar.
- Las ramas viven horas o pocos días. Las funcionalidades grandes se ocultan detrás de un permiso o módulo deshabilitado hasta estar completas.

---

## 9. Documentación

| Documento | Dónde | Cuándo se actualiza |
|---|---|---|
| Decisiones (ADR) | `docs/03-registro-decisiones.md` → `docs/decisions/` | Al cerrar cada paso o al cambiar una decisión |
| Diseño por paso (P1–P9) | `docs/architecture`, `security`, `database` | Al aprobar cada paso |
| Requerimientos por módulo (HU, RF, RN) | `docs/requirements/<módulo>.md` | Antes de construir cada módulo (P11+) |
| API | OpenAPI generado automáticamente desde el código | En cada compilación |
| Runbooks | `docs/runbooks/` | Antes de producción: copias, restauración por empresa, despliegue, reversión |
| README | Raíz | Cuando cambia cómo se ejecuta el proyecto |
| CHANGELOG | Raíz | En cada versión etiquetada |

---

## 10. Riesgos

| ID | Riesgo | Mitigación |
|---|---|---|
| R-P7-1 | El cliente generado queda desactualizado frente al backend | Se regenera en CI; si hay diferencias sin confirmar, el CI falla |
| R-P7-2 | Una actualización de la PWA interrumpe una venta | Recarga solo sin venta en curso; versión de esquema en la sincronización |
| R-P7-3 | Diferencias de cálculo (IVA, descuento) entre caja y servidor | El mismo conjunto de casos de prueba se ejecuta en TypeScript y en C# (R-P5-1) |
| R-P7-4 | Datos reales cargados por error en la demo | Aviso visible de "Ambiente de demostración" y política de datos ficticios |

---

## 11. Bloque para `03-registro-decisiones.md`

```markdown
| ADR | Título | Estado | Paso |
|---|---|---|---|
| ADR-047 | Frontend por módulo de negocio (espejo del backend), componentes standalone y zoneless, estado con signals por funcionalidad, sin NgRx | Propuesta | P7 |
| ADR-048 | Cliente TypeScript generado desde OpenAPI; interceptores de credenciales, XSRF, correlación y errores | Propuesta | P7 |
| ADR-049 | Sistema visual nuevo con tokens de diseño sobre PrimeNG; POS táctil y operable por teclado; accesibilidad AA | Propuesta | P7 |
| ADR-050 | Monorepo GitHub (src, web, tests, docs, tools) según el árbol de P7 §3 | Propuesta | P7 |
| ADR-051 | Convenciones: dominio en español, términos técnicos en inglés; Conventional Commits; formato verificado en CI | Propuesta | P7 |
| ADR-052 | Trunk-based con main protegida y PR con CI; demo automática desde main; producción solo con etiqueta manual; SemVer único para backend y frontend | Propuesta | P7 |
| ADR-053 | Ambientes Local (Docker), Demo (Vercel Hobby + Supabase Free, sin datos reales) y Producción (ADR-006) | Propuesta | P7 |
```
