# P4 — Modelo de datos: núcleo y catálogo

**Proyecto:** Plataforma SaaS multiempresa para ferreterías
**Fecha:** 2026-11-02 · **Estado:** Aprobado (2026-11-02)
**Respeta:** ADR-000 a ADR-026, RN-POS-001, RN-POS-002
**Alcance:** empresas, configuración visual por empresa (CFG, ADR-064), planes y suscripciones, usuarios, roles, permisos, sucursales, bodegas, productos, variantes, códigos de barras, existencias, movimientos de inventario, auditoría, más las tablas de soporte del MVP (importación y outbox).
**Fuera de alcance:** ventas, pagos, caja, clientes, proveedores (P5); producción y centros de costos (P6).

---

## 1. Decisiones de modelado (resumen)

| # | Decisión | Etiqueta |
|---|---|---|
| M1 | **Cada producto es una unidad vendible (SKU)**. Las variantes (color, tamaño) son productos distintos que comparten un **grupo** opcional. No existe una tabla de "variantes" separada | Propuesta |
| M2 | **Precio base en el producto + precio opcional por sucursal** (la sucursal sin precio propio usa el base). Precios **con IVA incluido** y tarifa de IVA por producto (para facturación en la fase 4) | Confirmado (respuestas 2 y 3) |
| M3 | **Cada producto tiene su código de barras**; se admiten varios por producto, cada uno con un **factor** opcional (default 1). Ejemplo: cemento vendido por kilo cuyo bulto de 50 kg tiene su propio código con factor 50 | Confirmado / factor: Propuesta |
| M9 | **Venta por medida o peso**: tornillos, cemento y cable se venden por kilo, libra o metro con precio por unidad de medida; la caja acepta cantidades decimales según la unidad del producto. Sin integración con balanza en el MVP (cantidad digitada) | Confirmado / balanza: Futuro |
| M10 | **Una bodega por sucursal**: se crea automáticamente con la sucursal. La tabla se conserva para compras y producción; sin traslados entre bodegas en el MVP | Confirmado |
| M4 | **Existencia por bodega** (saldo) + **movimientos inmutables** (kárdex). El saldo se actualiza en la misma transacción que el movimiento | Propuesta |
| M5 | **Costo promedio ponderado** por producto y empresa | Propuesta |
| M6 | Usuario **global** (identidad) + **membresía** por empresa con roles y sucursales (ADR-018) | Aprobado |
| M7 | Roles y permisos **propios**, por empresa. No se usan las tablas de roles de ASP.NET Identity, porque son globales | Propuesta |
| M8 | Cantidades `numeric(14,3)` (metros de cable, kilos de puntillas); dinero `numeric(14,2)`; costos `numeric(14,4)` | Propuesta |

---

## 2. Convenciones (aplican a P4, P5 y P6)

| Regla | Detalle |
|---|---|
| Nombres | `snake_case`, en español, singular. Un esquema por módulo: `ten`, `seg`, `cfg`, `inv`, `imp`, `infra` (ADR-013, ADR-064) |
| Llave primaria | `id uuid` **v7**, generado en la aplicación (`Guid.CreateVersion7()`) |
| Multiempresa | `tenant_id uuid NOT NULL` como **primera columna** en tablas de negocio, con RLS (ADR-017). Llaves únicas e índices empiezan por `tenant_id` |
| Llaves foráneas | **Compuestas con `tenant_id`** entre tablas de negocio: `(tenant_id, x_id) → tabla(tenant_id, id)`. Requiere `UNIQUE (tenant_id, id)` en cada tabla referenciada |
| Fechas | `timestamptz` en UTC. Se muestran en la zona horaria de la empresa (America/Bogota por defecto) |
| Auditoría de fila | `creado_en`, `creado_por`, `actualizado_en`, `actualizado_por` en tablas editables |
| Concurrencia | Columna de sistema `xmin` como token de concurrencia optimista (ADR-016) |
| Borrado | **No se borran datos maestros referenciados**: `activo = false`. El borrado físico solo aplica a datos sin historia |
| Estados | `text` con `CHECK` sobre los valores permitidos (más fácil de migrar que los `enum` de PostgreSQL) |
| Inmutables | `inv.movimiento` y `seg.auditoria`: el rol `app_runtime` solo tiene INSERT y SELECT |

**Excepciones a RLS (documentadas):** las tablas de plataforma (`ten.empresa`, `ten.plan`, `ten.modulo`, `ten.plan_modulo`, `ten.suscripcion`, `ten.empresa_modulo`) y los catálogos globales (`seg.usuario`, `seg.permiso`, `inv.unidad_medida`). Solo las accede el código de su propio módulo; las pruebas de arquitectura lo verifican.

---

## 3. Diagrama entidad-relación

### 3.1 Empresas, planes y seguridad

```mermaid
erDiagram
    PLAN ||--o{ PLAN_MODULO : incluye
    MODULO ||--o{ PLAN_MODULO : "esta en"
    EMPRESA ||--o{ SUSCRIPCION : tiene
    PLAN ||--o{ SUSCRIPCION : "se contrata"
    EMPRESA ||--o{ EMPRESA_MODULO : habilita
    MODULO ||--o{ EMPRESA_MODULO : ""
    EMPRESA ||--|| EMPRESA_CONFIGURACION : configura
    EMPRESA ||--|| MARCA_EMPRESA : personaliza
    EMPRESA ||--o{ SUCURSAL : tiene
    SUCURSAL ||--o{ BODEGA : tiene

    USUARIO ||--o{ MEMBRESIA : "pertenece a"
    EMPRESA ||--o{ MEMBRESIA : ""
    EMPRESA ||--o{ ROL : define
    ROL ||--o{ ROL_PERMISO : agrupa
    PERMISO ||--o{ ROL_PERMISO : ""
    MEMBRESIA ||--o{ MEMBRESIA_ROL : asigna
    ROL ||--o{ MEMBRESIA_ROL : ""
    MEMBRESIA ||--o{ MEMBRESIA_SUCURSAL : "opera en"
    SUCURSAL ||--o{ MEMBRESIA_SUCURSAL : ""
    EMPRESA ||--o{ ACCESO_SOPORTE : recibe
    USUARIO ||--o{ ACCESO_SOPORTE : "abre (PlatformAdmin)"
    EMPRESA ||--o{ AUDITORIA : registra
```

### 3.2 Catálogo e inventario

```mermaid
erDiagram
    CATEGORIA ||--o{ CATEGORIA : "subcategoria de"
    CATEGORIA ||--o{ PRODUCTO : clasifica
    MARCA ||--o{ PRODUCTO : ""
    PRODUCTO_GRUPO ||--o{ PRODUCTO : "agrupa variantes"
    UNIDAD_MEDIDA ||--o{ PRODUCTO : "se vende en"
    PRODUCTO ||--o{ CODIGO_BARRAS : identifica
    PRODUCTO ||--o{ PRECIO_SUCURSAL : "precio diferente en"
    SUCURSAL ||--o{ PRECIO_SUCURSAL : ""
    PRODUCTO ||--o{ EXISTENCIA : "saldo por bodega"
    BODEGA ||--o{ EXISTENCIA : ""
    PRODUCTO ||--o{ MOVIMIENTO : kardex
    BODEGA ||--o{ MOVIMIENTO : ""
```

---

## 4. Diccionario de datos

Abreviaturas: **PK** llave primaria · **FK** llave foránea · **UQ** única · **NN** no nulo · **IX** índice.
Todas las tablas de negocio llevan además `tenant_id uuid NN`, las columnas de auditoría de fila (§2) y `UNIQUE (tenant_id, id)`. No se repiten abajo.

### 4.1 Esquema `ten` — empresas y plataforma

**`ten.empresa`** — Registro de cada ferretería cliente (el tenant). *Sin RLS: tabla de plataforma.*
| Columna | Tipo | Restricción | Nota |
|---|---|---|---|
| id | uuid | PK | Es el `tenant_id` de todas las demás tablas |
| tipo_documento | text | NN, CHECK ('NIT','CC','CE') | |
| numero_documento | text | NN | |
| digito_verificacion | smallint | | Solo NIT |
| razon_social | text | NN | |
| nombre_comercial | text | NN | Se muestra en recibos |
| estado | text | NN, CHECK ('prueba','activa','suspendida','cancelada') | ADR-021 |
| zona_horaria | text | NN, default 'America/Bogota' | |
| moneda | char(3) | NN, default 'COP' | |
| creado_en | timestamptz | NN | |
UQ (tipo_documento, numero_documento).

**`ten.empresa_configuracion`** — Preferencias de operación de la empresa. *Con RLS.* La marca visual pertenece a CFG (ADR-064).
| Columna | Tipo | Restricción | Nota |
|---|---|---|---|
| tenant_id | uuid | PK, FK → empresa | 1:1 |
| precios_incluyen_iva | boolean | NN, default true | Supuesto M2 |
| pie_recibo | text | | Texto libre del recibo |
| ajustes | jsonb | NN, default '{}' | Preferencias menores sin estructura fija (por ejemplo, formato de impresión). **No** guarda reglas de negocio |

**`ten.plan`** — Planes comerciales. *Global.*
| Columna | Tipo | Restricción |
|---|---|---|
| id | uuid | PK |
| codigo | text | NN, UQ |
| nombre | text | NN |
| precio_mensual | numeric(14,2) | NN |
| limite_sucursales | int | NN |
| limite_usuarios | int | NN |
| activo | boolean | NN |

**`ten.modulo`** — Catálogo de módulos del producto (INV, IMP, POS, REP, CLI…). *Global, cargado por migración.*
| Columna | Tipo | Restricción |
|---|---|---|
| codigo | text | PK (código de `02-convenciones`) |
| nombre | text | NN |
| es_base | boolean | NN (TEN y SEG siempre activos) |

**`ten.plan_modulo`** — Módulos incluidos en cada plan. PK (plan_id, modulo_codigo); FK a ambas.

**`ten.suscripcion`** — Historial contractual de cada empresa. *Sin RLS (plataforma).*
| Columna | Tipo | Restricción | Nota |
|---|---|---|---|
| id | uuid | PK | |
| tenant_id | uuid | NN, FK → empresa | |
| plan_id | uuid | NN, FK → plan | |
| estado | text | NN, CHECK ('prueba','vigente','vencida','cancelada') | |
| inicia_en / vence_en | date | NN / | |
| precio_pactado | numeric(14,2) | NN | Puede diferir del precio de lista |
IX (tenant_id, estado). Restricción: una sola suscripción `vigente` o `prueba` por empresa (índice único parcial).

**`ten.empresa_modulo`** — Módulos efectivamente habilitados (los del plan más los adicionales). Se recalcula al cambiar la suscripción y se consulta en cada petición (ADR-021). *Sin RLS.*
| Columna | Tipo | Restricción |
|---|---|---|
| tenant_id | uuid | PK, FK → empresa |
| modulo_codigo | text | PK, FK → modulo |
| origen | text | NN, CHECK ('plan','adicional','cortesia') |
| vence_en | date | |

**`ten.sucursal`** — Puntos físicos de la empresa.
| Columna | Tipo | Restricción |
|---|---|---|
| id | uuid | PK |
| codigo | text | NN |
| nombre | text | NN |
| direccion, ciudad, telefono | text | |
| activa | boolean | NN, default true |
UQ (tenant_id, codigo). El límite de sucursales del plan se valida en la aplicación.

**`ten.bodega`** — Lugar donde se guarda inventario; pertenece a una sucursal.
| Columna | Tipo | Restricción | Nota |
|---|---|---|---|
| id | uuid | PK | |
| sucursal_id | uuid | NN, FK compuesta → sucursal | |
| codigo | text | NN | |
| nombre | text | NN | |
| es_principal | boolean | NN | La caja vende desde la bodega principal de su sucursal. **MVP: una sola bodega por sucursal (Confirmado)**, creada automáticamente con la sucursal |
| permite_venta | boolean | NN, default true | |
| activa | boolean | NN | |
UQ (tenant_id, codigo); UQ parcial (tenant_id, sucursal_id) WHERE es_principal.

### 4.2 Esquema `seg` — usuarios, roles, permisos, auditoría

**`seg.usuario`** — Identidad global (ASP.NET Core Identity, mapeada a este esquema). *Sin `tenant_id`, sin RLS.*
| Columna | Tipo | Restricción | Nota |
|---|---|---|---|
| id | uuid | PK | |
| email / email_normalizado | text | NN / NN, UQ | |
| nombre_completo | text | NN | |
| password_hash | text | NN | Hash del framework |
| security_stamp | text | NN | Invalida sesiones al cambiar (ADR-023) |
| two_factor_habilitado | boolean | NN | |
| lockout_fin / intentos_fallidos | timestamptz / int | | |
| es_platform_admin | boolean | NN, default false | ADR-022; exige MFA |
| activo | boolean | NN | |
Más las tablas estándar de Identity para tokens y logins externos (`seg.usuario_token`, `seg.usuario_login`). **No** se usan `AspNetRoles` ni `AspNetUserRoles`.

**`seg.membresia`** — Vínculo usuario ↔ empresa.
| Columna | Tipo | Restricción | Nota |
|---|---|---|---|
| id | uuid | PK | |
| usuario_id | uuid | NN, FK → usuario | |
| estado | text | NN, CHECK ('activa','suspendida') | |
| todas_las_sucursales | boolean | NN, default false | Si es true, se ignora `membresia_sucursal` |
UQ (tenant_id, usuario_id). IX (usuario_id), usado al iniciar sesión para listar las empresas del usuario.

**`seg.permiso`** — Catálogo global de permisos, cargado por migración desde el código (`inv.productos.editar`, `pos.caja.cerrar`…). *Global.*
| Columna | Tipo | Restricción |
|---|---|---|
| codigo | text | PK |
| modulo_codigo | text | NN, FK → ten.modulo |
| descripcion | text | NN |

**`seg.rol`** — Roles definidos por cada empresa.
| Columna | Tipo | Restricción | Nota |
|---|---|---|---|
| id | uuid | PK | |
| nombre | text | NN | |
| descripcion | text | | |
| es_sistema | boolean | NN | Creado desde plantilla (Administrador, General, Cajero). No se puede eliminar; el Administrador no puede quedar sin permisos de seguridad |
UQ (tenant_id, nombre).

**`seg.rol_permiso`** — PK (tenant_id, rol_id, permiso_codigo); FK compuesta → rol; FK → permiso.
**`seg.membresia_rol`** — PK (tenant_id, membresia_id, rol_id); FK compuestas.
**`seg.membresia_sucursal`** — PK (tenant_id, membresia_id, sucursal_id); FK compuestas.

**Plantillas de roles al crear una empresa (Confirmado 2026-11-02):**

| Rol | Puede | No puede |
|---|---|---|
| **Administrador** | Todo dentro de su empresa. Es el **dueño del sistema** en la ferretería y el **único que carga productos (manual o Excel), cambia precios y modifica inventario** | — |
| **General** | Vender y consultar (productos, precios, existencias, ventas, reportes) | Cargar o editar productos y precios, importar Excel, tocar inventario o faltantes, eliminar o desactivar registros, anular ventas, administrar usuarios, roles, sucursales, configuración y suscripción |
| **Cajero** | Vender, abrir y cerrar su caja, consultar productos y precios | Modificar productos, precios o inventario |
| ~~Bodeguero~~ | **Eliminado** por decisión del propietario (2026-11-02) | — |

Los permisos de "eliminar" incluyen desactivar maestros y anular documentos (`*.eliminar`, `*.anular`), porque en el modelo no hay borrado físico (§2).

> **Regla:** cada empresa debe tener siempre al menos una membresía activa con el rol Administrador. La aplicación lo valida al quitar roles o suspender usuarios. Esto evita el problema del mockup, donde se podía borrar al último administrador.

**`seg.acceso_soporte`** — Accesos temporales de soporte (ADR-022).
| Columna | Tipo | Restricción |
|---|---|---|
| id | uuid | PK |
| admin_usuario_id | uuid | NN, FK → usuario (es_platform_admin) |
| motivo | text | NN |
| modo | text | NN, CHECK ('lectura','escritura') |
| inicia_en / expira_en | timestamptz | NN / NN, CHECK (expira_en > inicia_en) |
| cerrado_en | timestamptz | |

**`seg.auditoria`** — Registro inmutable (ADR-024). `tenant_id` es **nullable** para eventos de plataforma; RLS con una política que también permite las filas nulas solo al administrador de plataforma.
| Columna | Tipo | Restricción | Nota |
|---|---|---|---|
| id | uuid | PK | |
| tenant_id | uuid | | |
| usuario_id | uuid | | Null para procesos del sistema |
| ocurrido_en | timestamptz | NN | |
| accion | text | NN | `crear`, `editar`, `anular`, `login_ok`, `login_fallido`, `acceso_soporte`… |
| entidad / entidad_id | text / uuid | | |
| antes / despues | jsonb | | Solo los campos que cambiaron |
| ip | inet | | |
| caja_id | uuid | | Sin FK (la caja se define en P5) |
| correlacion_id | text | | Mismo id que los logs |
IX (tenant_id, ocurrido_en DESC); IX (tenant_id, entidad, entidad_id). *Futuro:* particionar por mes cuando supere unos millones de filas.

### 4.3 Esquema `inv` — catálogo e inventario

**`inv.unidad_medida`** — Catálogo global (UND, MT, KG, LB, GL, LT, CJ, ROLLO…). *Global.*
| Columna | Tipo | Restricción | Nota |
|---|---|---|---|
| codigo | text | PK | |
| nombre | text | NN | |
| permite_decimales | boolean | NN | Metros, kilos y libras sí; unidades no. La caja valida la cantidad (M9) |
| codigo_dian | text | | *Futuro*: código para facturación electrónica |

**`inv.categoria`** — Clasificación jerárquica (Herramientas › Eléctricas).
| Columna | Tipo | Restricción |
|---|---|---|
| id | uuid | PK |
| padre_id | uuid | FK compuesta → categoria (null = raíz) |
| nombre | text | NN |
| activa | boolean | NN |
UQ (tenant_id, padre_id, nombre) con `NULLS NOT DISTINCT`. Profundidad máxima de 3 niveles, validada en la aplicación.

**`inv.marca`** — Bosch, Stanley, Pintuco… Columnas: id (PK), nombre (NN). UQ (tenant_id, nombre). *Justificación:* búsqueda en la caja y reportes por marca.

**`inv.producto_grupo`** — Agrupa variantes de un mismo artículo (por ejemplo, "Vinilo Tipo 1" en varios colores y tamaños).
| Columna | Tipo | Restricción | Nota |
|---|---|---|---|
| id | uuid | PK | |
| nombre | text | NN | |
| atributos | text[] | NN | Nombres de los atributos que varían: `{color, capacidad}` |

**`inv.producto`** — Unidad vendible (SKU). Es la entidad central.
| Columna | Tipo | Restricción | Nota |
|---|---|---|---|
| id | uuid | PK | |
| codigo | text | NN | SKU interno. Si la importación no lo trae, se genera un consecutivo por empresa |
| nombre | text | NN | **Único campo obligatorio para el usuario** (`01`, módulo B) |
| descripcion | text | | |
| categoria_id | uuid | FK compuesta → categoria | |
| marca_id | uuid | FK compuesta → marca | |
| grupo_id | uuid | FK compuesta → producto_grupo | Null = sin variantes |
| atributos | jsonb | NN, default '{}' | Valores de variante: `{"color":"blanco","capacidad":"1 gal"}` |
| unidad_medida_codigo | text | NN, FK → unidad_medida, default 'UND' | |
| tipo | text | NN, CHECK ('inventariable','servicio') | Servicio: no mueve inventario (domicilios y alquiler en la fase 4) |
| precio_venta | numeric(14,2) | NN, CHECK (≥ 0), default 0 | **Precio base**, con IVA incluido (M2), por unidad de medida (por kilo, metro, unidad). **Un precio de 0 bloquea la venta** hasta definirlo |
| tarifa_iva | numeric(5,2) | NN, default 19, CHECK (IN 0, 5, 19) | Supuesto; se valida con el contador. *Fase 4:* la facturación distingue "exento" de "excluido" (ambos sin IVA); se agregará la columna cuando se diseñe FAC |
| costo_promedio | numeric(14,4) | NN, default 0 | M5; lo actualizan las entradas |
| activo | boolean | NN, default true | |
UQ (tenant_id, codigo). IX (tenant_id, grupo_id). Índice de búsqueda por nombre: trigramas (`pg_trgm`) sobre (tenant_id, nombre), para que la caja encuentre "tornillo 5mm" con errores de escritura. **Verificar que la extensión esté disponible en Supabase** (P10.1).

**`inv.precio_sucursal`** — Precio distinto del base en una sucursal (M2). Solo existen filas para las sucursales con precio propio.
| Columna | Tipo | Restricción | Nota |
|---|---|---|---|
| tenant_id, producto_id, sucursal_id | uuid | **PK compuesta**; FK compuestas | |
| precio_venta | numeric(14,2) | NN, CHECK (> 0) | Con IVA incluido |
| actualizado_en | timestamptz | NN | |
**Precio efectivo** = `precio_sucursal.precio_venta` si existe; si no, `producto.precio_venta`. La caja descarga ya resuelto el precio de su sucursal (catálogo offline, ADR-015). La importación de Excel admite una columna de precio por sucursal (por ejemplo `precio_SUC01`); vacía = usa el base. Cambios de precio quedan en auditoría.

**`inv.codigo_barras`** — Códigos que identifican un producto (M3).
| Columna | Tipo | Restricción | Nota |
|---|---|---|---|
| id | uuid | PK | |
| producto_id | uuid | NN, FK compuesta → producto | |
| codigo | text | NN | |
| factor | numeric(14,3) | NN, default 1, CHECK (> 0) | Unidades que descuenta un escaneo (caja de 100 = 100) |
| es_principal | boolean | NN | Se imprime en etiquetas |
UQ (tenant_id, codigo): **un código no puede apuntar a dos productos en la misma empresa**. UQ parcial (tenant_id, producto_id) WHERE es_principal.

**`inv.existencia`** — Saldo actual por producto y bodega (M4).
| Columna | Tipo | Restricción | Nota |
|---|---|---|---|
| tenant_id, bodega_id, producto_id | uuid | **PK compuesta**; FK compuestas | Sin `id` propio |
| cantidad | numeric(14,3) | NN, default 0 | **Sin CHECK ≥ 0**: el caso residual offline de RN-POS-001 puede dejarla negativa. La regla se hace cumplir en la aplicación con actualización condicionada (P2 §5.3) |
| stock_minimo | numeric(14,3) | | Para la alerta de stock bajo; null = sin alerta |
| actualizado_en | timestamptz | NN | |
IX parcial (tenant_id) WHERE cantidad < 0, para listar rápidamente lo que hay que revisar.

**`inv.movimiento`** — Kárdex inmutable (solo INSERT).
| Columna | Tipo | Restricción | Nota |
|---|---|---|---|
| id | uuid | PK | |
| bodega_id, producto_id | uuid | NN, FK compuestas | |
| tipo | text | NN, CHECK ('inicial','ajuste_entrada','ajuste_salida','venta','devolucion_venta','traslado_salida','traslado_entrada','compra','produccion_entrada','produccion_consumo') | Los tres últimos llegan en las fases 3 y 4 |
| cantidad | numeric(14,3) | NN, CHECK (≠ 0) | **Con signo**: positiva entra, negativa sale. El saldo es la suma |
| costo_unitario | numeric(14,4) | NN | Costo en el momento del movimiento |
| saldo_resultante | numeric(14,3) | NN | Saldo de la bodega después del movimiento (kárdex legible) |
| documento_tipo | text | NN | 'VENTA', 'AJUSTE', 'IMPORTACION', 'TRASLADO'… |
| documento_id | uuid | NN | Id del documento de origen. **Sin FK** a propósito: puede ser de varios módulos (ADR-014) |
| motivo | text | | Obligatorio en ajustes (validado en la aplicación) |
| usuario_id | uuid | | |
| ocurrido_en | timestamptz | NN | Para ventas offline, la hora de la venta, no la de sincronización |
IX (tenant_id, producto_id, bodega_id, ocurrido_en). **UQ (tenant_id, documento_tipo, documento_id, producto_id, bodega_id)**: impide registrar dos veces la salida de una misma venta, refuerza la idempotencia de ADR-015. Si una venta tiene el mismo producto en dos líneas, se agrupa en un solo movimiento.

**Consistencia saldo ↔ kárdex:** un trabajo nocturno compara `existencia.cantidad` con la suma de movimientos y alerta si difieren. *Futuro:* particionar `movimiento` por año.

### 4.4 Esquemas `imp` e `infra` — soporte del MVP

**`imp.trabajo`** — Una importación de Excel (flujo de `01`, módulo B).
| Columna | Tipo | Restricción |
|---|---|---|
| id | uuid | PK |
| definicion | text | NN ('INV.PRODUCTOS'; luego clientes, proveedores) |
| archivo_ruta | text | NN (Storage, ruta por empresa) |
| estado | text | NN, CHECK ('cargado','validando','con_errores','listo','confirmando','completado','fallido','cancelado') |
| total_filas, filas_validas, filas_con_error | int | NN |
| resumen | jsonb | Resultado final (creados, actualizados, omitidos) |

**`imp.fila`** — Filas del archivo para previsualizar y corregir. PK (tenant_id, trabajo_id, numero_fila); `datos jsonb NN`, `errores jsonb`, `accion text CHECK ('crear','actualizar','omitir')`. Se eliminan 30 días después de completado el trabajo (datos sin historia).

**`infra.outbox`** — Efectos posteriores a una transacción (ADR-008, ADR-014).
| Columna | Tipo | Restricción |
|---|---|---|
| id | uuid | PK |
| tenant_id | uuid | NN |
| tipo | text | NN ('INV.StockBajo', 'POS.VentaSinStock'…) |
| payload | jsonb | NN |
| creado_en | timestamptz | NN |
| procesado_en | timestamptz | |
| intentos | int | NN, default 0 |
| ultimo_error | text | |
IX parcial (creado_en) WHERE procesado_en IS NULL.

### 4.5 Esquema `cfg` — configuración visual por empresa (ADR-064)

**`cfg.marca_empresa`** — Personalización visual del tenant. Una fila por empresa; el nombre legal y comercial siguen en `ten.empresa`. *Con RLS.*
| Columna | Tipo | Restricción | Nota |
|---|---|---|---|
| tenant_id | uuid | PK, FK → ten.empresa(id) | Identidad del tenant; asignada desde la sesión |
| logo_ruta | text | | Clave opaca de un objeto en Storage privado; nunca una URL pública |
| color_primario | text | | Token semántico validado; null = valor predeterminado del tema |
| color_secundario | text | | Token semántico validado; null = valor predeterminado del tema |
| actualizado_en | timestamptz | NN | UTC; el cambio se registra también en `seg.auditoria` |

La tabla no almacena CSS arbitrario ni datos de autorización. `seg.permiso` conserva el catálogo de permisos; `cfg.marca.ver` habilita lectura a los roles iniciales y `cfg.marca.gestionar` solo al Administrador. El borrado de la personalización restaura los tokens por defecto; no elimina el registro tenant.

---

## 5. Reglas de negocio que el modelo hace cumplir

| Código | Regla | Dónde |
|---|---|---|
| RN-INV-001 | El nombre es el único dato obligatorio de un producto; el código interno se genera si falta | Aplicación + `NOT NULL` |
| RN-INV-002 | Un código de barras identifica un solo producto por empresa | UQ (tenant_id, codigo) |
| RN-INV-003 | Todo cambio de existencia se registra como movimiento; nunca se edita el saldo a mano | Aplicación + permisos del rol de BD |
| RN-INV-004 | Los ajustes de inventario exigen motivo y quedan en auditoría | Aplicación + `seg.auditoria` |
| RN-INV-005 | Un producto con precio 0 no se puede vender | Aplicación (POS) |
| RN-POS-001 | Sin stock suficiente no se vende (P2 §5.4) | Actualización condicionada de `existencia` |
| RN-SEG-001 | Cada empresa conserva al menos un Administrador activo | Aplicación |

---

## 6. Estrategia de migraciones

| Aspecto | Propuesta |
|---|---|
| Herramienta | EF Core Migrations en un proyecto `Ferreteria.Migrations` que reúne las configuraciones de todos los módulos (un solo `AppDbContext`, ADR-013) |
| SQL propio dentro de migraciones | Políticas RLS, permisos (`GRANT`) del rol `app_runtime`, vistas de lectura para REP, índices de trigramas, índices parciales |
| Datos semilla por migración | Módulos, permisos, unidades de medida, planes iniciales. Las plantillas de roles se crean al dar de alta cada empresa |
| Aplicación | Script SQL idempotente generado en CI, revisado en el pull request, ejecutado **antes** del despliegue con el rol propietario (nunca con `app_runtime`) |
| Compatibilidad | **Expandir y luego contraer**: primero se agrega (columna nueva nullable o con default), se despliega el código y solo en una versión posterior se elimina lo viejo. Así la versión anterior de la app (y las cajas offline, ADR-015) sigue funcionando durante el despliegue |
| Cambios destructivos | Prohibidos sin copia previa verificada y aprobación explícita |
| Verificación en CI | 1) aplicar todas las migraciones desde cero en Testcontainers; 2) prueba T14: toda tabla con `tenant_id` tiene RLS, política y FK compuestas; 3) pruebas de aislamiento T1–T16 |

---

## 7. Riesgos

| ID | Riesgo | Mitigación |
|---|---|---|
| R-P4-1 | Productos sin variantes reales terminan duplicados en lugar de agrupados | Grupo opcional; la importación sugiere agrupar por nombre base (Futuro) |
| R-P4-2 | El costo promedio queda mal si las entradas iniciales no traen costo | La importación pide el costo de forma opcional; los reportes de margen marcan los productos sin costo |
| R-P4-3 | `inv.movimiento` crece rápido | Índices por empresa y producto; particionado anual como Futuro |
| R-P4-4 | Saldo y kárdex se desincronizan por un error | Ambos en la misma transacción + conciliación nocturna con alerta |
| R-P4-5 | `pg_trgm` no disponible en Supabase | Verificar en P10.1; plan B: búsqueda por prefijo con índice normal |

---

## 8. Respuestas del propietario (2026-11-02)

| # | Tema | Respuesta | Efecto en el modelo |
|---|---|---|---|
| 1 | Usuario general | Rol dentro de cada ferretería: vende y consulta. No toca inventario ni faltantes, no carga productos, no elimina ni hace tareas del Administrador, que es el dueño (aclaración del propietario: "validar" = consultar) | Plantilla de rol **General** (§4.2) |
| 2 | Precio por sucursal | Sí, puede variar un poco; se define al cargar los productos | Tabla `inv.precio_sucursal` + columna por sucursal en la importación |
| 3 | IVA | Precios con IVA incluido | Confirmado M2 |
| 4 | Presentaciones | Por unidad o por caja; cada producto tiene su código de barras; tornillos, cemento y cable por medida o peso con valor unitario | M3 y M9 |
| 5 | Bodegas | Una por sucursal | M10; sin traslados entre bodegas en el MVP |

**Regla confirmada (RN-SEG-002):** solo el Administrador carga productos (manualmente o por Excel), cambia precios y modifica inventario.

**Rol Bodeguero:** eliminado (2026-11-02). Las plantillas son Administrador, General y Cajero.

---

## 9. Bloque para `03-registro-decisiones.md`

```markdown
| ADR | Título | Estado | Paso |
|---|---|---|---|
| ADR-027 | Producto = unidad vendible (SKU); variantes como productos que comparten un grupo opcional con atributos jsonb | Aprobada (2026-11-02) | P4 |
| ADR-028 | Precio base en el producto + precio opcional por sucursal (inv.precio_sucursal); con IVA incluido; tarifa de IVA por producto | Aprobada (2026-11-02) | P4 |
| ADR-029 | Código de barras por producto (admite varios), con factor opcional; único por empresa. Venta por medida o peso con cantidades decimales según la unidad | Aprobada (2026-11-02) | P4 |
| ADR-030 | Inventario: saldo por bodega (existencia) + kárdex inmutable con cantidad con signo; mismo documento no genera dos movimientos (UQ); conciliación nocturna | Aprobada (2026-11-02) | P4 |
| ADR-031 | Costo promedio ponderado por producto y empresa | Aprobada (2026-11-02) | P4 |
| ADR-032 | Roles y permisos propios por empresa (sin roles de ASP.NET Identity); usuario global en seg.usuario; plantillas Administrador, General, Cajero | Aprobada (2026-11-02) | P4 |
| ADR-035 | Una bodega por sucursal, creada automáticamente; sin traslados entre bodegas en el MVP | Aprobada (2026-11-02) | P4 |
| ADR-033 | Convenciones de datos: snake_case en español, UUID v7, tenant_id primera columna, FK compuestas, timestamptz UTC, xmin, estados con CHECK, borrado lógico de maestros | Aprobada (2026-11-02) | P4 |
| ADR-034 | Migraciones EF Core con SQL propio para RLS/permisos/vistas; script revisado y aplicado antes del despliegue con rol propietario; expandir y contraer | Aprobada (2026-11-02) | P4 |
```
