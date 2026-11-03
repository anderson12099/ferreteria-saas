# P5 — Modelo de datos: comercial

**Proyecto:** Plataforma SaaS multiempresa para ferreterías
**Fecha:** 2026-11-02 · **Estado:** Propuesta ajustada con las respuestas del propietario (§8)
**Respeta:** ADR-000 a ADR-035, RN-POS-001, RN-POS-002, RN-SEG-002 y las convenciones de P4 §2

---

## 1. Alcance de este paso

Según **ADR-003** (alcance reducido del MVP), el detalle completo se hace solo para lo que entra en el MVP. El resto se deja **identificado y con sus puntos de conexión preparados**, sin tablas definitivas, y se diseña en su fase.

| Área | Nivel en P5 | Fase |
|---|---|---|
| **Ventas y detalle** | Diseño completo | MVP |
| **Medios de pago y pagos** (extensibles) | Diseño completo | MVP |
| **Caja**: cajas, sesiones, retiros, arqueo | Diseño completo | MVP |
| Clientes, crédito y cartera | Esbozo + puntos de conexión (no necesarios en el MVP, §8) | Fase 3 |
| Proveedores, compras y recepciones | Esbozo + puntos de conexión | Fase 3 |
| Facturación electrónica | Esbozo + puntos de conexión | Fase 4 |
| Cotizaciones | Esbozo + puntos de conexión | Fase 5 |

**Cambios sobre entidades ya aprobadas en P4 (requieren tu validación):**
1. `seg.usuario` + columna `pin_autorizacion_hash text` (nullable): PIN del Administrador para autorizar descuentos, anulaciones y devoluciones desde la caja, incluso sin internet (§4, C9).
2. `inv.movimiento.documento_tipo` admite `'VENTA'`, `'ANULACION_VENTA'` y `'DEVOLUCION_VENTA'` (los tipos de movimiento ya estaban previstos).

---

## 2. Decisiones de modelado

| # | Decisión | Etiqueta |
|---|---|---|
| C1 | **La venta guarda una copia** del nombre, la unidad, el precio cobrado y el IVA de cada producto. Cambiar el producto después no altera ventas pasadas | Propuesta |
| C2 | **Varios pagos por venta** (pago mixto: parte efectivo, parte Daviplata). Cada pago referencia un **medio de pago** configurable por empresa | Propuesta |
| C3 | **Medios de pago por empresa** con un **tipo** fijo (efectivo, transferencia, tarjeta, otro). La empresa crea los suyos (Nequi, Daviplata, transferencia Bancolombia…) sin cambiar el código. Solo el tipo *efectivo* cuenta para el arqueo del cajón | Propuesta (patrón Strategy, ADR-016) |
| C4 | **Caja = punto de venta registrado en un equipo**, con prefijo y consecutivo propios. Al registrar o volver a registrar el equipo, el servidor fija el número inicial, así dos equipos nunca emiten el mismo número | Propuesta |
| C5 | **Sesión de caja** (apertura → ventas → cierre) con identificador generado en el equipo, así puede abrirse sin internet (RN-POS-002). Solo una sesión abierta por caja | Propuesta |
| C6 | **IVA calculado por línea** a partir del precio con IVA incluido: `base = total / (1 + tarifa)`, `iva = total − base`; totales en pesos enteros | Supuesto (validar con contador) |
| C7 | **Anular** es un estado de la venta, no un borrado, y **solo se puede mientras la sesión de caja de esa venta siga abierta** (mismo día). Devuelve el inventario con un movimiento nuevo | Confirmado (anulación completa) / límite por sesión: Propuesta |
| C9 | **Descuentos solo autorizados por el Administrador, al finalizar la venta**, sobre el total. El descuento se reparte entre las líneas para que el IVA quede bien calculado. La autorización se hace en la caja con el **PIN del Administrador** (verificado por el servidor en línea; sin internet, contra una copia cifrada con hash lento en el equipo, con bloqueo tras 3 intentos) | Confirmado / mecanismo PIN: Propuesta |
| C10 | **Ventas de días anteriores** (sesión ya cerrada) no se anulan: se registra una **devolución total**, un documento nuevo en la sesión actual que reintegra el inventario y registra el reembolso, sin alterar el cierre de caja ya hecho. Solo el Administrador; **exige conexión** (ADR-001) | Propuesta |
| C8 | El recibo del MVP lleva la leyenda **"Documento no válido como factura"**, porque no es un documento fiscal electrónico (riesgo señalado en P0) | Propuesta |

---

## 3. Diagrama entidad-relación (MVP)

```mermaid
erDiagram
    SUCURSAL ||--o{ CAJA : tiene
    CAJA ||--o{ SESION_CAJA : abre
    SESION_CAJA ||--o{ VENTA : registra
    SESION_CAJA ||--o{ DEVOLUCION : "reembolsa en"
    VENTA ||--o| DEVOLUCION : "devuelta por"
    MEDIO_PAGO ||--o{ DEVOLUCION : ""
    SESION_CAJA ||--o{ ARQUEO : "se cierra con"
    MEDIO_PAGO ||--o{ ARQUEO : ""
    VENTA ||--|{ VENTA_LINEA : contiene
    PRODUCTO ||--o{ VENTA_LINEA : "se vende en"
    VENTA ||--|{ PAGO : "se paga con"
    MEDIO_PAGO ||--o{ PAGO : ""
    VENTA ||..o{ MOVIMIENTO_INVENTARIO : "genera (P4)"
    CLIENTE |o..o{ VENTA : "fase 3"
    VENTA |o..o| DOCUMENTO_ELECTRONICO : "fase 4"
```

---

## 4. Diccionario de datos — esquema `pos` (MVP)

Todas las tablas llevan `tenant_id`, RLS, FK compuestas, `UNIQUE (tenant_id, id)` y las columnas de auditoría de fila (P4 §2), que no se repiten aquí.

**`pos.medio_pago`** — Medios de pago que acepta la empresa (C3).
| Columna | Tipo | Restricción | Nota |
|---|---|---|---|
| id | uuid | PK | |
| nombre | text | NN | "Efectivo", "Nequi", "Datáfono Bancolombia"… |
| tipo | text | NN, CHECK ('efectivo','transferencia','tarjeta','otro') | Determina el comportamiento; *Futuro:* 'credito' (fase 3) |
| requiere_referencia | boolean | NN | Transferencias y tarjetas: número de comprobante obligatorio |
| permite_cambio | boolean | NN | Solo efectivo: el cliente entrega más y se le da vuelto |
| orden | smallint | NN | Orden en la pantalla de cobro |
| activo | boolean | NN | |
UQ (tenant_id, nombre). Al crear la empresa se siembran **Efectivo** y **Daviplata** (Confirmado: sin datáfono). El Administrador puede agregar otros (Nequi, transferencia bancaria) sin cambios de código.

**`pos.caja`** — Punto de venta registrado en un equipo (C4).
| Columna | Tipo | Restricción | Nota |
|---|---|---|---|
| id | uuid | PK | |
| sucursal_id | uuid | NN, FK compuesta → ten.sucursal | Vende desde la bodega de su sucursal (ADR-035) |
| codigo | text | NN | "CAJA1" |
| prefijo | text | NN | Prefijo del número de recibo: "C1-" |
| dispositivo_id | uuid | | Equipo vinculado; null = sin registrar |
| numero_inicial_asignado | bigint | NN, default 1 | Número desde el que empieza el equipo actual |
| ultimo_numero_recibido | bigint | NN, default 0 | Último consecutivo sincronizado |
| registrada_en | timestamptz | | |
| activa | boolean | NN | Desactivarla invalida la sincronización del equipo (R-P3-6) |
UQ (tenant_id, codigo); UQ (tenant_id, prefijo).
**Registro de equipo:** el Administrador vincula la caja a un equipo; el servidor asigna `numero_inicial_asignado = ultimo_numero_recibido + 1`. Si se borran los datos del navegador, el equipo debe registrarse de nuevo y recibe un número inicial nuevo: nunca se repite un consecutivo.

**`pos.sesion_caja`** — Turno de caja (C5).
| Columna | Tipo | Restricción | Nota |
|---|---|---|---|
| id | uuid | PK | Generado en el equipo |
| caja_id | uuid | NN, FK compuesta → caja | |
| estado | text | NN, CHECK ('abierta','cerrada') | |
| abierta_en | timestamptz | NN | Hora del equipo (puede ser sin internet) |
| abierta_por | uuid | NN | Usuario |
| base_inicial | numeric(14,2) | NN, CHECK (≥ 0) | Efectivo con que arranca el cajón |
| cerrada_en / cerrada_por | timestamptz / uuid | | El cierre exige conexión (RN-POS-002) |
| diferencia_total | numeric(14,2) | | Contado − esperado, sumando medios |
| observaciones | text | | Obligatorio si hay diferencia |
UQ parcial (tenant_id, caja_id) WHERE estado = 'abierta': **una sola sesión abierta por caja**.

> **Retiros durante el día:** no se hacen (Confirmado). El efectivo se retira solo al cierre. *Futuro:* tabla `pos.movimiento_caja` (retiros e ingresos con motivo) si cambia esa práctica.

**`pos.arqueo`** — Cierre de la sesión, por medio de pago.
| Columna | Tipo | Restricción | Nota |
|---|---|---|---|
| tenant_id, sesion_caja_id, medio_pago_id | uuid | **PK compuesta** | |
| esperado | numeric(14,2) | NN | Calculado por el servidor |
| contado | numeric(14,2) | NN | Declarado por el cajero |
| diferencia | numeric(14,2) | NN | contado − esperado |
**Efectivo esperado** = base inicial + pagos en efectivo de ventas completadas de la sesión − cambio entregado − reembolsos en efectivo de devoluciones registradas en la sesión. (Las ventas anuladas no suman.) Para los demás medios: suma de sus pagos. El cierre queda en auditoría (ADR-024).

**`pos.venta`** — Encabezado de la venta.
| Columna | Tipo | Restricción | Nota |
|---|---|---|---|
| id | uuid | PK | **Generado en el equipo**: llave de idempotencia (ADR-015) |
| caja_id | uuid | NN, FK compuesta | |
| sesion_caja_id | uuid | NN, FK compuesta | |
| bodega_id | uuid | NN, FK compuesta | Bodega de la sucursal de la caja |
| numero | bigint | NN | Consecutivo de la caja; se muestra como prefijo + número |
| estado | text | NN, CHECK ('completada','anulada','devuelta') | |
| ocurrida_en | timestamptz | NN | Hora real de la venta |
| sincronizada_en | timestamptz | NN | Hora de llegada al servidor |
| origen | text | NN, CHECK ('en_linea','offline') | |
| vendedor_id | uuid | NN | Usuario que vendió |
| subtotal | numeric(14,2) | NN | Suma de bases sin IVA |
| total_iva | numeric(14,2) | NN | |
| total_descuento | numeric(14,2) | NN, default 0 | Descuento sobre el total, con IVA (C9) |
| descuento_autorizado_por | uuid | | Administrador que lo aprobó |
| descuento_motivo | text | | |
| total | numeric(14,2) | NN, CHECK (≥ 0) | Con IVA |
| cambio | numeric(14,2) | NN, default 0 | Vuelto entregado en efectivo |
| sin_stock | boolean | NN, default false | Caso residual de RN-POS-001; genera alerta |
| version_esquema | smallint | NN | Formato con que llegó desde la caja (ADR-015) |
| cliente_id | uuid | | **Null en el MVP**; FK en la fase 3 |
| anulada_en / anulada_por / motivo_anulacion | timestamptz / uuid / text | | Motivo obligatorio al anular |
UQ (tenant_id, caja_id, numero). IX (tenant_id, ocurrida_en DESC); IX (tenant_id, sesion_caja_id). CHECK: si `estado = 'anulada'`, los campos de anulación no son nulos; si `total_descuento > 0`, `descuento_autorizado_por` no es nulo.

**`pos.venta_linea`** — Detalle (C1).
| Columna | Tipo | Restricción | Nota |
|---|---|---|---|
| tenant_id, venta_id, linea | uuid, uuid, smallint | **PK compuesta** | |
| producto_id | uuid | NN, FK compuesta → inv.producto | |
| descripcion | text | NN | Copia del nombre al vender |
| unidad_medida_codigo | text | NN | Copia |
| cantidad | numeric(14,3) | NN, CHECK (> 0) | Decimal si la unidad lo permite (ADR-029) |
| codigo_barras | text | | Código escaneado, si hubo |
| factor | numeric(14,3) | NN, default 1 | Del código escaneado; las unidades descontadas son cantidad × factor |
| precio_unitario | numeric(14,2) | NN | **Precio cobrado** con IVA, por unidad de medida |
| descuento | numeric(14,2) | NN, default 0 | Parte del descuento total asignada a la línea, proporcional a su valor |
| tarifa_iva | numeric(5,2) | NN | Copia |
| base | numeric(14,2) | NN | Sin IVA (C6) |
| iva | numeric(14,2) | NN | |
| total | numeric(14,2) | NN | Con IVA |
| costo_unitario | numeric(14,4) | NN | Costo promedio al vender; permite calcular el margen en reportes |

**`pos.pago`** — Pagos de la venta (C2).
| Columna | Tipo | Restricción | Nota |
|---|---|---|---|
| id | uuid | PK | |
| venta_id | uuid | NN, FK compuesta | |
| medio_pago_id | uuid | NN, FK compuesta | |
| monto | numeric(14,2) | NN, CHECK (> 0) | Valor aplicado a la venta |
| recibido | numeric(14,2) | | Solo efectivo: lo que entregó el cliente |
| referencia | text | | Obligatoria si el medio lo exige |
**Regla:** suma de `monto` = `venta.total` (validado en la aplicación al crear la venta, en línea u offline). IX (tenant_id, venta_id).

**`pos.devolucion`** — Devolución total de una venta de una sesión ya cerrada (C10).
| Columna | Tipo | Restricción | Nota |
|---|---|---|---|
| id | uuid | PK | |
| venta_id | uuid | NN, FK compuesta → venta | UQ (tenant_id, venta_id): una venta se devuelve una sola vez |
| sesion_caja_id | uuid | NN, FK compuesta | Sesión **actual**, abierta, donde sale el reembolso |
| medio_pago_reembolso_id | uuid | NN, FK compuesta → medio_pago | Por defecto, el mismo medio con que se pagó |
| monto | numeric(14,2) | NN | Igual al total de la venta (devolución completa) |
| motivo | text | NN | |
| autorizada_por | uuid | NN | Administrador |
| ocurrida_en | timestamptz | NN | |
Efectos: la venta pasa a `devuelta`; movimiento de inventario `devolucion_venta` con `documento_tipo = 'DEVOLUCION_VENTA'`; el reembolso cuenta en el arqueo de la sesión actual. Las devoluciones **parciales** no entran en el MVP (Confirmado).

**Vistas de lectura para REP (ADR-014):** `pos.v_ventas_diarias` (por sucursal, caja, vendedor y medio de pago), `pos.v_productos_vendidos` (cantidades, ventas y margen), `pos.v_sesiones_caja` (aperturas, cierres y diferencias).

---

## 5. Flujos y efectos en otros módulos

| Evento | En `pos` | En `inv` (misma transacción, ADR-014) | Outbox |
|---|---|---|---|
| Venta (en línea) | Venta + líneas + pagos | Salida condicionada por producto (RN-POS-001); si no hay stock suficiente, **se rechaza toda la venta** | `INV.StockBajo` si queda por debajo del mínimo |
| Venta (sincronizada offline) | Igual; si ya existe el id → "ya registrada" | Salida; si no alcanza, se registra igual con `sin_stock = true` | `POS.VentaSinStock` |
| Descuento | Total con descuento + PIN del Administrador | — | — |
| Anulación (solo Administrador, sesión abierta) | Estado `anulada` + motivo | Movimiento `devolucion_venta` con `documento_tipo = 'ANULACION_VENTA'` | — |
| Devolución total (solo Administrador, sesión cerrada, en línea) | `pos.devolucion` + venta `devuelta` | Movimiento `devolucion_venta` con `documento_tipo = 'DEVOLUCION_VENTA'` | — |
| Cierre de sesión | Arqueo por medio de pago | — | — |

---

## 6. Áreas futuras: esbozo y puntos de conexión

Se diseñan en detalle en su fase (ADR-003). Aquí solo se fija **cómo se conectan** con lo aprobado, para no tener que rehacer nada.

| Área (módulo) | Entidades previstas | Punto de conexión ya preparado |
|---|---|---|
| **Clientes, crédito y cartera** (CLI, fase 3) | `cli.cliente` (documento, contacto, cupo de crédito, días de plazo), `cli.cuenta_por_cobrar` (por venta a crédito), `cli.abono` | `pos.venta.cliente_id` (nullable); nuevo tipo de medio de pago `'credito'` que, en lugar de entrar a caja, crea la cuenta por cobrar. Datos personales del cliente: aplica la Ley 1581 (ADR-026) |
| **Proveedores, compras y recepciones** (PRV, fase 3) | `prv.proveedor`, `prv.orden_compra` + líneas, `prv.recepcion` + líneas, `prv.cuenta_por_pagar`, `prv.pago_proveedor` | La recepción genera `inv.movimiento` tipo `'compra'` (ya previsto) y recalcula `inv.producto.costo_promedio` (ADR-031) |
| **Facturación electrónica** (FAC, fase 4) | `fac.resolucion` (numeración autorizada por la DIAN), `fac.documento_electronico` (venta, tipo, número, CUFE/CUDE, estado ante la DIAN, XML y PDF en Storage, respuesta del proveedor) | `IFacturadorElectronico` (Adapter, ADR-016) hacia un proveedor tecnológico autorizado, **API por verificar**. La venta conserva base, IVA y tarifa por línea, que es lo que necesita el documento electrónico. Exento vs excluido: se agrega en esa fase (P4) |
| **Cotizaciones** (COT, fase 5) | `cot.cotizacion` + líneas, estados (borrador, enviada, aceptada, vencida, convertida) | "Convertir en venta" crea una `pos.venta` normal; la cotización guarda el id de la venta. No reserva inventario (Supuesto) |

---

## 7. Riesgos

| ID | Riesgo | Mitigación |
|---|---|---|
| R-P5-1 | Diferencias de redondeo entre el IVA por línea y el total | Cálculo en un solo lugar del dominio, probado con casos límite; el mismo código en la caja (TypeScript) se valida contra el del servidor con casos compartidos |
| R-P5-2 | Consecutivos repetidos si el navegador pierde sus datos | Volver a registrar el equipo asigna un número inicial nuevo; UQ (tenant_id, caja_id, numero) |
| R-P5-3 | El cliente cree que el recibo es una factura | Leyenda "Documento no válido como factura" (C8) |
| R-P5-4 | Cierre de caja bloqueado por ventas offline sin sincronizar | La caja muestra cuántas ventas faltan; el cierre solo se habilita con 0 pendientes |
| R-P5-5 | Fraude en caja (descuentos, anulaciones, devoluciones) | Solo con PIN del Administrador; motivo obligatorio; todo en auditoría; reporte de descuentos, anulaciones y devoluciones por cajero y por día |
| R-P5-6 | PIN del Administrador vulnerado en un equipo sin internet | Hash lento, bloqueo tras 3 intentos, cambio de PIN invalida la copia local; cada uso queda auditado al sincronizar |

---

## 8. Respuestas del propietario (2026-11-02)

| # | Tema | Respuesta | Efecto |
|---|---|---|---|
| 1 | Descuentos | Solo los da el Administrador, al finalizar la venta; van en el MVP | C9: descuento sobre el total con PIN del Administrador |
| 2 | Anulaciones | Solo anulación completa, pero no sin límite de fecha; lo de días anteriores se maneja de otra manera | C7 (anular solo con la sesión abierta) + C10 (devolución total para sesiones cerradas) |
| 3 | Medios de pago | Sin datáfono; Daviplata | Siembra: Efectivo y Daviplata; ampliable |
| 4 | Retiros | No durante el día; solo al cierre | Se quita `pos.movimiento_caja` del MVP |
| 5 | Datos del cliente | No por ahora | `cliente_id` nulo en el MVP |

**Sobre tu pregunta "¿para el sistema y control de clientes es necesario?":** para el MVP **no**. Se vuelve necesario cuando llegue cualquiera de estas tres cosas: (a) **ventas a crédito y cartera**, porque hay que saber quién debe; (b) **facturación electrónica**, porque la DIAN exige identificar al comprador (o usar "consumidor final" cuando aplica); (c) **fidelización o e-commerce**, para historial de compras. El modelo ya está preparado (`pos.venta.cliente_id`), así que agregarlo después no rompe nada.

**Cambio respecto a `01-contexto-producto.md`:** el archivo dice "efectivo, transferencia, tarjeta". Ahora queda: **efectivo y Daviplata** en el MVP, sin datáfono; el modelo sigue siendo extensible.

---

## 9. Bloque para `03-registro-decisiones.md`

```markdown
| ADR | Título | Estado | Paso |
|---|---|---|---|
| ADR-036 | P5 detallado solo para el MVP (ventas, pagos, caja); clientes, compras, facturación y cotizaciones esbozados con puntos de conexión (coherente con ADR-003) | Propuesta | P5 |
| ADR-037 | Venta con copia de descripción, precio cobrado, IVA y costo por línea; anulación como estado + movimiento de devolución de inventario | Propuesta | P5 |
| ADR-038 | Pagos múltiples por venta; medios de pago por empresa con tipo fijo; siembra Efectivo y Daviplata (sin datáfono); solo efectivo entra al arqueo del cajón | Propuesta | P5 |
| ADR-039 | Caja registrada a un equipo con prefijo y consecutivo; el servidor asigna el número inicial en cada registro del equipo | Propuesta | P5 |
| ADR-040 | Sesión de caja con id generado en el equipo (apertura offline), una abierta por caja, sin retiros durante el día, arqueo por medio de pago al cierre, cierre en línea con 0 ventas pendientes | Propuesta | P5 |
| ADR-041 | IVA por línea desde precio con IVA incluido, totales en pesos enteros; recibo con leyenda "Documento no válido como factura" | Propuesta | P5 |
| ADR-042 | Descuentos solo del Administrador, al finalizar la venta, sobre el total y prorrateados por línea; autorización con PIN del Administrador (seg.usuario.pin_autorizacion_hash), válida offline con hash lento y bloqueo | Propuesta | P5 |
| ADR-043 | Anulación completa solo con la sesión de caja abierta; ventas de sesiones cerradas se resuelven con devolución total (pos.devolucion) en la sesión actual, en línea, solo Administrador; sin devoluciones parciales en el MVP | Propuesta | P5 |
```
