# P2 — Arquitectura de software y patrones

**Proyecto:** Plataforma SaaS multiempresa para ferreterías
**Fecha:** 2026-11-02 · **Estado:** Aprobado (2026-11-02)
**Respeta:** ADR-000 a ADR-009 (`03-registro-decisiones.md`)
**Fuera de alcance aquí:** estrategia de aislamiento multiempresa y modelo de seguridad (P3), tablas (P4–P6), estructura del frontend en detalle (P7).

---

## 1. Resumen de la recomendación

| Tema | Decisión propuesta |
|---|---|
| Estilo general | **Monolito modular**: una sola aplicación .NET desplegable, dividida en módulos con fronteras estrictas |
| Organización interna de cada módulo | **Por funcionalidad (vertical slices)**; modelo de dominio rico **solo** donde hay reglas de negocio (ventas, inventario, caja) |
| Clean Architecture / hexagonal | **No como estructura de capas**; solo el principio de puertos y adaptadores para servicios externos |
| DDD | **Estratégico sí** (módulos = contextos delimitados, lenguaje del negocio); **táctico solo** en ventas, inventario y caja |
| Fronteras entre módulos | Un proyecto por módulo, todo `internal` salvo su contrato público; el compilador impide usar internos de otro módulo |
| Datos | Una base de datos y **un solo DbContext**, con un **esquema PostgreSQL por módulo** |
| Comunicación entre módulos | **Llamadas síncronas a contratos públicos** dentro de la misma transacción; **outbox** para efectos posteriores (correos, alertas) |
| Transacciones | Una transacción por comando HTTP |
| POS offline | Sincronización por lotes, **idempotente y versionada** |
| Errores | Errores de negocio como resultados tipados → respuestas `ProblemDetails` (RFC 9457); excepciones solo para lo inesperado |

**Por qué:** un solo desarrollador, plazo de 1 a 3 meses y menos de 50 empresas en el año 3. Esta combinación da fronteras que permiten crecer (o extraer un módulo en el futuro) sin pagar hoy el costo de sistemas distribuidos.

---

## 2. Monolito modular vs microservicios

| | **Monolito modular** | Microservicios | Monolito tradicional (sin módulos) |
|---|---|---|---|
| Despliegue | 1 aplicación | 1 por servicio | 1 aplicación |
| Transacción venta + inventario | Una transacción local | Sagas / consistencia eventual obligatoria | Una transacción local |
| Costo de infraestructura | 1 App Service (ADR-006) | N servicios + mensajería + gateway | 1 App Service |
| Operación para 1 desarrollador | Baja | Muy alta | Baja |
| Fronteras entre áreas del negocio | Explícitas y verificadas | Físicas | Se degradan con el tiempo |
| Evolución | Se puede extraer un módulo si algún día lo exige la escala | — | Reescritura |

**Decisión propuesta: monolito modular.** Microservicios: **descartado** (sobreingeniería; no hay equipos independientes ni escala que lo justifique). Monolito sin módulos: **descartado** (con 12 módulos previstos, el acoplamiento haría inmantenible el producto).

---

## 3. Módulos

Códigos según `02-convenciones-documentacion.md`.

| Módulo | Código | Responsabilidad | Fase |
|---|---|---|---|
| Empresas y estructura | **TEN** | Empresas (tenants), identidad legal, sucursales, bodegas, planes y módulos habilitados | MVP |
| Configuración visual | **CFG** | Logotipo y colores semánticos de la marca por empresa; no modifica la identidad legal de TEN | MVP, alcance inicial ADR-064 |
| Seguridad | **SEG** | Usuarios, roles, permisos, sesiones, auditoría | MVP |
| Productos e inventario | **INV** | Catálogo, códigos de barras, precios, existencias por bodega, movimientos | MVP |
| Importación | **IMP** | Motor genérico: plantilla → carga → previsualización → validación → corrección → confirmación → resumen | MVP |
| Ventas, POS y caja | **POS** | Ventas, medios de pago, sesiones de caja, sincronización offline, recibos | MVP |
| Reportes | **REP** | Consultas de solo lectura sobre los demás módulos | MVP (básicos) |
| Clientes / Proveedores y compras | CLI / PRV | Cartera y crédito / órdenes, recepción, cuentas por pagar | Fase 3 |
| Facturación | FAC | Integración con proveedor tecnológico DIAN | Fase 4 |
| Producción de pintura / Centros de costos | PRD / CCS | Fórmulas, órdenes, costos / servicios y alquiler | Fase 4 |
| Cotizaciones / E-commerce y chatbot / Externos | COT / ECO / EXT | — | Fases 5–6 (Futuro) |

> **Decisión de agrupación (Propuesta):** caja y medios de pago quedan dentro de **POS**, porque la venta y el cobro cambian juntos y deben ser atómicos. Si en la fase 4 la caja crece (egresos, arqueos, bancos), se separa como módulo propio.

### 3.1 Dependencias permitidas (MVP)

```mermaid
flowchart TD
    SK["SharedKernel<br/>(contexto de empresa y usuario, tipos comunes)"]
    TEN["TEN · Empresas"] --> SK
    CFG["CFG · Marca visual por empresa"] --> SK
    CFG --> TENc["TEN (contrato público)"]
    CFG --> SEGc["SEG (contrato público)"]
    SEG["SEG · Seguridad"] --> SK
    SEG --> TEN
    INV["INV · Productos e inventario"] --> TEN
    INV --> IMPc["IMP (contrato)"]
    POS["POS · Ventas y caja"] --> INV
    POS --> TEN
    IMP["IMP · Importación"] --> SK
    REP["REP · Reportes<br/>(solo lectura)"] -. "vistas de lectura" .-> INV
    REP -. "vistas de lectura" .-> POS
    API["Host API<br/>(composición, autenticación, middleware)"] --> TEN & CFG & SEG & INV & IMP & POS & REP
```

**Reglas:**
1. Las dependencias van en un solo sentido; **no se permiten ciclos**.
2. Un módulo solo usa el **contrato público** de otro (interfaces y DTOs), nunca sus entidades ni su base de datos.
3. **IMP no conoce a INV.** INV registra en IMP una definición de importación de productos (patrón Strategy). Los módulos futuros (clientes, proveedores) harán lo mismo sin tocar IMP.
4. **REP solo lee**, a través de vistas SQL que cada módulo publica y mantiene. Nunca escribe.
5. Las reglas se verifican con **pruebas de arquitectura** en CI (por ejemplo NetArchTest), además del uso de `internal`.

---

## 4. Estructura interna: vertical slices + dominio donde aporta

### 4.1 Alternativas

| | Clean Architecture (4 capas por módulo) | Hexagonal completa | **Vertical slices + dominio selectivo** |
|---|---|---|---|
| Proyectos por módulo | 4 (Domain, Application, Infrastructure, API) | 2–3 | **1** |
| Agregar una pantalla CRUD | Tocar 4 capas | Tocar puerto + adaptador + caso de uso | **1 carpeta** |
| Reglas de negocio complejas | Bien aisladas | Bien aisladas | Bien aisladas **donde existen** (entidades con comportamiento) |
| Abstracción sobre EF Core | Repositorios propios | Puertos de persistencia | **Ninguna**: EF Core ya es repositorio y unidad de trabajo |
| Esfuerzo para un desarrollador | Alto | Alto | Bajo |

**Decisión propuesta:** vertical slices. Clean Architecture y hexagonal **no** se adoptan como estructura de capas: duplicarían archivos sin resolver un problema de este producto. Del enfoque hexagonal se conserva **solo** la idea de puertos y adaptadores para **servicios externos** (§6, patrón Adapter).

### 4.2 Forma de un módulo

```mermaid
flowchart LR
    subgraph Modulo["Proyecto Ferreteria.Modules.Pos"]
        direction TB
        C["Contracts/ (público)<br/>interfaces + DTOs que otros módulos pueden usar"]
        F["Features/ (internal)<br/>RegistrarVenta/, SincronizarVentas/, AbrirCaja/…<br/>endpoint + request + validador + handler"]
        D["Domain/ (internal)<br/>Venta, LineaVenta, Pago, SesionCaja<br/>(entidades con reglas)"]
        P["Persistence/ (internal)<br/>configuración EF Core, esquema 'pos', vistas de lectura"]
        F --> D
        F --> P
    end
```

- **Funcionalidades simples (CRUD):** el handler usa el DbContext directamente; sin entidades "ricas" artificiales.
- **Funcionalidades con reglas** (vender, mover inventario, abrir o cerrar caja): las invariantes viven en la entidad (por ejemplo, `Venta.AgregarPago()` rechaza pagos que superen el total). Así se pueden probar sin base de datos.
- **Mediador:** no se usa MediatR (P1, §5). El endpoint llama al handler, que se inyecta directamente.

### 4.3 Solución .NET (Propuesta, se detalla en P7)

```
src/
  Ferreteria.Api/                 host: composición, autenticación, middleware, ProblemDetails
  Ferreteria.SharedKernel/        contexto de empresa/usuario, Result, Money, tipos base, AppDbContext
  Ferreteria.Modules.Tenancy/     TEN
  Ferreteria.Modules.Seguridad/   SEG
  Ferreteria.Modules.Inventario/  INV
  Ferreteria.Modules.Importacion/ IMP
  Ferreteria.Modules.Pos/         POS
  Ferreteria.Modules.Reportes/    REP
tests/
  Ferreteria.ArchitectureTests/   reglas de dependencias
  Ferreteria.Modules.*.Tests/     unitarias e integración (Testcontainers)
web/
  ferreteria-app/                 Angular 21 (estructura en P7)
```

---

## 5. Datos, transacciones y comunicación

### 5.1 Un DbContext, un esquema por módulo

| | **Un DbContext + esquema por módulo** | Un DbContext por módulo | Una base de datos por módulo |
|---|---|---|---|
| Venta + salida de inventario atómica | Sí, un `SaveChanges` | Requiere compartir conexión y transacción entre contextos | Imposible sin sagas |
| Propiedad de las tablas | Por esquema (`inv.*`, `pos.*`) y entidades `internal` | Por contexto | Física |
| Complejidad | **Baja** | Media | Alta |

**Decisión propuesta:** un solo `AppDbContext` en SharedKernel que carga, al arrancar, las configuraciones de cada módulo. Como las entidades son `internal` a su módulo, **POS no puede ni nombrar** una entidad de INV: el compilador hace cumplir la propiedad de los datos.

> **A validar con prueba de concepto en P10.1:** que EF Core aplique correctamente configuraciones y entidades `internal` de varios ensamblados. Plan B: un DbContext por módulo compartiendo conexión y transacción.

### 5.2 Comunicación entre módulos

| Situación | Mecanismo | Ejemplo |
|---|---|---|
| Debe ocurrir **en la misma transacción** | Llamada síncrona al contrato público | POS confirma una venta → `IMovimientosInventario.RegistrarSalidas(...)` de INV |
| Puede ocurrir **después** y no debe perderse | Evento en la tabla **outbox** (misma transacción), procesado al final de la petición y por el barrido de Supabase Cron (ADR-008 revisado en P8) | Venta registrada → alerta de stock bajo, correo, actualizar resumen de reportes |
| Solo lectura para reportes | Vistas SQL publicadas por cada módulo | REP lee `pos.v_ventas_diarias` |

No se usan eventos de dominio en memoria como mecanismo general: para lo síncrono basta una llamada explícita, que es más fácil de seguir y depurar.

### 5.3 Transacciones y concurrencia

- **Una transacción por comando HTTP:** el handler termina con un único `SaveChanges`.
- **Existencias:** se actualizan con incrementos atómicos y condicionados en SQL (`cantidad = cantidad - x WHERE cantidad >= x`), no leyendo y reescribiendo el valor; así dos cajas en línea no venden la misma última unidad (RN-POS-001).
- **Concurrencia optimista** (columna `xmin` de PostgreSQL) en lo que se edita a mano: precios, sesión de caja.

### 5.4 Flujo de una venta sin internet (ADR-001)

```mermaid
sequenceDiagram
    participant C as Caja (Angular PWA)
    participant L as IndexedDB
    participant A as API .NET
    participant DB as PostgreSQL
    C->>L: Guarda venta (id UUID generado en el equipo, consecutivo de la caja, precios aplicados)
    Note over C,L: Imprime el recibo y sigue vendiendo
    C-->>A: Al reconectar: POST /api/pos/ventas/sincronizar (lote, versionEsquema)
    loop por cada venta, en su propia transacción
        A->>DB: ¿Ya existe ese id? → responde "ya registrada" (idempotente)
        A->>DB: Inserta venta + pagos, salida de inventario (permite negativo), evento en outbox
    end
    A-->>C: Resultado por venta (registrada / ya existía / rechazada + motivo)
    C->>L: Marca las ventas sincronizadas; conserva las rechazadas para revisión
```

**Reglas de sincronización (Propuesta):**
1. **Idempotencia:** el id de la venta es único en la base de datos. Reenviar el lote no duplica ventas.
2. **El precio cobrado se respeta:** el servidor no recalcula una venta offline con precios nuevos; registra la diferencia si la hay.
3. **Sin stock no se vende (RN-POS-001, Confirmado).** En línea, el servidor rechaza la venta si la existencia no alcanza. Sin internet, la caja descuenta sobre su copia local del stock y **bloquea** el producto cuando llega a cero. Caso residual: si dos cajas sin internet venden la misma última unidad, la segunda venta ya ocurrió físicamente; el servidor **la registra igual** y genera una alerta de "venta sin stock" para revisión e inventario. Rechazarla perdería el registro de una venta real.
4. **Versión de esquema en cada lote:** una caja que estuvo offline durante un despliegue puede enviar el formato anterior. La API acepta la versión vigente y la anterior.
5. Ventas rechazadas (producto inexistente, caja de otra empresa): **no se pierden**; quedan visibles en la caja para resolverlas.

---

## 6. Evaluación de patrones

| Patrón | Problema que resolvería | Dónde | Veredicto |
|---|---|---|---|
| **Repository** | Aislar el acceso a datos | — | **NO usar** genérico. EF Core `DbSet` ya es un repositorio; envolverlo agrega código sin beneficio |
| **Unit of Work** | Agrupar cambios en una transacción | `DbContext` | **Usar el de EF Core**; NO crear uno propio |
| **Inyección de dependencias** | Desacoplar y permitir pruebas | Todo el backend y Angular | **Usar** (contenedor integrado de .NET y de Angular) |
| **Factory** | Creación compleja con validaciones | `Venta.Crear(...)`, `Venta.DesdeSincronizacion(...)` | **Usar como métodos de fábrica estáticos** en entidades; NO clases Factory |
| **Strategy** | Comportamiento intercambiable | Medios de pago (efectivo, transferencia, tarjeta, futuros); definiciones de importación por entidad; cálculo de impuestos (futuro) | **Usar** |
| **Adapter (puertos y adaptadores)** | Aislar servicios externos | `IAlmacenArchivos` (Supabase Storage), `IEnviadorCorreo`, `IFacturadorElectronico` (fase 4) | **Usar** solo para externos |
| **Domain Events** | Reaccionar a hechos del negocio | Outbox para efectos posteriores | **Usar limitado** (solo outbox, §5.2) |
| **Specification** | Reutilizar criterios de consulta | — | **NO usar**: LINQ y métodos de extensión bastan |
| **State** | Transiciones válidas de estado | Venta, sesión de caja, trabajo de importación | **Usar la forma ligera**: enum + métodos que validan la transición. NO clases por estado |
| **DTO** | No exponer entidades | Request/response de cada endpoint y contratos entre módulos | **Usar** (records inmutables) |
| **CQRS** | Separar lecturas y escrituras | Comandos usan entidades; consultas y reportes usan proyecciones `AsNoTracking` o vistas SQL | **Usar la forma ligera**. NO bases de datos separadas ni event sourcing |
| **Mediator (MediatR)** | Desacoplar endpoint y handler | — | **NO usar** (licencia comercial; inyección directa es suficiente) |
| **Outbox** | No perder efectos cuando algo falla después de guardar | Eventos de POS e INV | **Usar** (ADR-008) |
| **Result** | Errores de negocio sin excepciones | Handlers → `ProblemDetails` | **Usar** |

---

## 7. Transversales

| Aspecto | Propuesta |
|---|---|
| Errores | Errores esperados como `Result` → `ProblemDetails` con código de error estable (por ejemplo `POS.CAJA_CERRADA`). Excepciones solo para fallos inesperados, capturadas por un middleware global que registra y responde 500 sin detalles internos |
| Validación | FluentValidation en cada request; respuesta 400 con errores por campo |
| API | Minimal APIs agrupadas por módulo (`/api/inv/...`, `/api/pos/...`), documentadas con OpenAPI; cliente TypeScript generado para Angular |
| Contexto de empresa y usuario | Objeto por petición en SharedKernel; **cómo se resuelve y se aísla se define en P3** |
| Logs | Serilog con empresa, usuario, caja e id de correlación en cada evento (ADR-009) |
| Frontend | Espeja los módulos del backend: una carpeta por módulo con rutas cargadas bajo demanda; el POS tiene sus propios servicios offline. Detalle en P7 |

---

## 8. Riesgos y preguntas

| ID | Riesgo | Mitigación |
|---|---|---|
| R-P2-1 | Las fronteras entre módulos se erosionan con el tiempo | `internal` por defecto + pruebas de arquitectura en CI |
| R-P2-2 | EF Core no maneja como se espera entidades `internal` de varios ensamblados | Prueba de concepto en P10.1; plan B en §5.1 |
| R-P2-3 | Cajas con una versión vieja de la app sincronizan después de un despliegue | Versión de esquema en el lote; la API acepta la versión actual y la anterior |
| R-P2-4 | La sincronización falla a mitad del lote | Una transacción por venta y resultado por venta; el lote se puede reenviar sin duplicar |

**Reglas de negocio confirmadas por el propietario (2026-11-02):**
- **RN-POS-001:** no se puede vender un producto sin stock suficiente (ver §5.4, regla 3, para el caso residual sin internet).
- **RN-POS-002:** la caja se puede abrir sin internet (base inicial registrada localmente y sincronizada después). El cierre de caja exige conexión, para que todas las ventas estén sincronizadas. *(El cierre con conexión es Propuesta.)*

---

## 9. Bloque para `03-registro-decisiones.md`

```markdown
| ADR | Título | Estado | Paso |
|---|---|---|---|
| ADR-010 | Monolito modular en .NET; microservicios descartados | Propuesta | P2 |
| ADR-011 | Módulos MVP: TEN, SEG, INV, IMP, POS (incluye caja y medios de pago), REP; dependencias en un solo sentido verificadas con pruebas de arquitectura | Propuesta | P2 |
| ADR-012 | Un proyecto por módulo, `internal` por defecto; organización por vertical slices; dominio rico solo en ventas, inventario y caja; sin capas Clean/hexagonal | Propuesta | P2 |
| ADR-013 | Un solo AppDbContext con esquema PostgreSQL por módulo (validar con prueba de concepto en P10.1) | Propuesta | P2 |
| ADR-014 | Comunicación entre módulos: contratos síncronos en la misma transacción; outbox para efectos posteriores; REP lee vistas SQL | Propuesta | P2 |
| ADR-015 | Sincronización offline por lotes, idempotente (id de venta generado en el equipo), versionada, una transacción por venta, precio cobrado respetado | Propuesta | P2 |
| ADR-016 | Patrones: usar DI, Strategy, Adapter (externos), Outbox, DTO, Result, CQRS ligero, State ligero, métodos de fábrica; NO usar Repository genérico, UoW propio, Specification, MediatR | Propuesta | P2 |
```

**Reglas confirmadas:** RN-POS-001 (sin stock no se vende), RN-POS-002 (apertura de caja sin internet).
