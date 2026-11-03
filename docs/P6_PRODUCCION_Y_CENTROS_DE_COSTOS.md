# P6 — Modelo de datos: producción de pintura y centros de costos (esbozo)

**Proyecto:** Plataforma SaaS multiempresa para ferreterías
**Fecha:** 2026-11-02 · **Estado:** Propuesta (esbozo)
**Respeta:** ADR-000 a ADR-043

> **Nivel de detalle:** producción (PRD) y centros de costos (CCS) son de la **fase 4** y están fuera del MVP (ADR-003). Este paso fija las entidades, las reglas de cálculo y **cómo se conectan con lo ya aprobado**, para que el modelo de P4–P5 no tenga que rehacerse. Columnas, índices y diccionario completo se definen al iniciar la fase 4.

---

## 1. Producción de pintura (PRD)

### 1.1 Pregunta que decide el diseño (para la fase 4)

En ferreterías hay dos formas de "producir pintura" que se modelan distinto:

| | **A. Fabricación por lotes** | **B. Mezcla a la medida (entintado)** |
|---|---|---|
| Qué es | Se fabrica una cantidad (por ejemplo, 100 galones de vinilo blanco) que entra a inventario y se vende después | El cliente pide un color; se mezcla en el momento una base con colorantes y se vende de inmediato |
| Orden de producción | Sí, con estados y costos | Normalmente no; la fórmula se aplica dentro de la venta |
| Inventario | Entra producto terminado y salen materias primas | Salen base y colorantes; no hay producto terminado almacenado |
| Lotes | Útiles si se requiere trazabilidad | No aplica |

`01-contexto-producto.md` habla de "fórmulas, órdenes, costos, rendimientos", lo que apunta a **A**. **Decisión pendiente:** ¿la ferretería hace A, B o ambas? El esbozo cubre A y deja preparada B.

### 1.2 Entidades previstas (esquema `prd`)

```mermaid
erDiagram
    PRODUCTO ||--o{ FORMULA : "resultado"
    FORMULA ||--|{ FORMULA_COMPONENTE : "lleva"
    PRODUCTO ||--o{ FORMULA_COMPONENTE : "insumo"
    FORMULA ||--o{ ORDEN_PRODUCCION : "se ejecuta en"
    ORDEN_PRODUCCION ||--|{ CONSUMO : "esperado vs real"
    ORDEN_PRODUCCION ||--o{ COSTO_ADICIONAL : "mano de obra, indirectos"
    ORDEN_PRODUCCION ||..o{ MOVIMIENTO_INVENTARIO : "consumo y entrada (P4)"
```

| Entidad | Propósito | Campos clave |
|---|---|---|
| `prd.formula` | Receta versionada de un producto terminado | producto resultado, versión, cantidad que rinde (por ejemplo, 1 lote = 20 gal), activa |
| `prd.formula_componente` | Insumos por lote | producto insumo (base, colorante, aditivo, envase), cantidad, unidad |
| `prd.orden_produccion` | Ejecución de una fórmula | fórmula y versión **copiadas**, cantidad planeada y real, bodega, estado (`borrador`, `en_proceso`, `terminada`, `anulada`), fechas |
| `prd.consumo` | Consumo de cada insumo | esperado (fórmula × lotes), real, diferencia, costo unitario |
| `prd.costo_adicional` | Mano de obra e indirectos de la orden | tipo, valor, descripción |
| `prd.lote` | **Solo si se justifica trazabilidad** (por ejemplo, reclamos por color o vencimiento de la pintura) | código, fecha, orden de origen. **Futuro, no se crea por defecto** |

### 1.3 Reglas de cálculo

- **Al terminar una orden** (una sola transacción, ADR-014):
  1. Salen los insumos de la bodega: movimientos `produccion_consumo` (ya previstos en P4) por la **cantidad real**.
  2. Entra el producto terminado: movimiento `produccion_entrada` por la cantidad real producida.
  3. **Costo unitario del producto terminado** = (Σ consumo real × costo promedio del insumo + mano de obra + indirectos) ÷ cantidad producida.
  4. Ese costo entra al **costo promedio ponderado** del producto terminado (ADR-031).
- **Rendimiento** = cantidad real producida ÷ cantidad esperada según la fórmula. Se reporta por orden y por fórmula.
- **Desperdicio por insumo** = consumo real − consumo esperado.
- Opción B (entintado): la línea de venta de una pintura "a la medida" referenciaría una fórmula y descontaría sus componentes en lugar del producto. Se diseña si la respuesta de §1.1 lo exige.

---

## 2. Centros de costos y servicios (CCS)

### 2.1 Idea central

Un **centro de costos** es una unidad del negocio de la que se quiere conocer la rentabilidad: *Tienda*, *Producción de pintura*, *Domicilios (instalación de chapas)*, *Alquiler de herramientas*. Ingresos y costos se **etiquetan** con un centro; la rentabilidad sale de sumar lo etiquetado.

| Entidad | Propósito |
|---|---|
| `ccs.centro_costo` | Catálogo por empresa, con tipo (`tienda`, `produccion`, `servicio`, `alquiler`, `otro`) y estado. Extensible: un tipo nuevo no requiere tablas nuevas |
| `ccs.orden_servicio` | Servicio a domicilio: cliente (requiere CLI, fase 3), dirección, técnico, fecha programada, estado (`programada`, `en_curso`, `terminada`, `cancelada`), materiales usados (salen de inventario), cobro (genera una `pos.venta` con un producto tipo `servicio`) |
| `ccs.herramienta_alquiler` | Herramienta disponible para alquiler, como activo individual (serial, estado: `disponible`, `alquilada`, `mantenimiento`, `baja`) |
| `ccs.contrato_alquiler` | Cliente, herramientas, salida, devolución esperada y real, tarifa por día, depósito, estado. El cobro genera una venta; el depósito se registra aparte |

### 2.2 Rentabilidad por centro de costos

```
Rentabilidad(centro, período) =
    Ingresos etiquetados (líneas de venta del centro, sin IVA)
  − Costo de lo vendido (costo_unitario × cantidad en esas líneas)
  − Costos directos (materiales de servicios, costos de órdenes de producción)
  − Gastos asignados al centro (gastos de la fase 3, con centro de costos)
```

- Cada **línea de venta** y cada **gasto** llevará `centro_costo_id`. Por defecto la línea toma el centro del producto (los productos tipo servicio de domicilio → *Domicilios*) o el de la caja (*Tienda*).
- Gastos comunes (arriendo, servicios públicos) se reparten con una regla de distribución configurable. *Futuro*, con el módulo de gastos.

---

## 3. Cambios previstos sobre entidades aprobadas (fase 4, no ahora)

Todos son **aditivos** (expandir y contraer, ADR-034): ninguno rompe lo construido en el MVP.

| Entidad aprobada | Cambio previsto | Motivo |
|---|---|---|
| `inv.producto.tipo` | Agregar `'alquilable'` al CHECK | Herramientas de alquiler |
| `inv.producto` | `centro_costo_id` (nullable) | Centro por defecto del producto |
| `pos.venta_linea` | `centro_costo_id` (nullable) | Rentabilidad por centro |
| `pos.venta_linea` | `formula_id` (nullable) | Solo si se adopta el entintado (opción B) |
| `inv.movimiento.documento_tipo` | `'PRODUCCION'`, `'SERVICIO'`, `'ALQUILER'` | Trazabilidad del kárdex |

---

## 4. Decisiones pendientes (fase 4)

1. Producción de pintura: ¿fabricación por lotes, mezcla a la medida o ambas? (§1.1)
2. ¿Se necesita trazabilidad por lote de pintura?
3. Servicios a domicilio: ¿el técnico es un usuario del sistema (con acceso desde el celular) o solo un nombre en la orden?
4. Alquiler: ¿se cobra depósito? ¿Se cobra por día, por hora o por evento?

---

## 5. Bloque para `03-registro-decisiones.md`

```markdown
| ADR | Título | Estado | Paso |
|---|---|---|---|
| ADR-044 | P6 como esbozo: PRD y CCS se detallan al iniciar la fase 4; los cambios sobre entidades aprobadas serán solo aditivos | Propuesta | P6 |
| ADR-045 | Producción: fórmula versionada + orden con consumo esperado vs real; al terminar, consumo y entrada de inventario en una transacción; costo unitario = (MP real + mano de obra + indirectos) / cantidad producida; lotes solo si se justifica | Propuesta | P6 |
| ADR-046 | Centros de costos genéricos por tipo; ingresos y costos etiquetados por centro (línea de venta, gasto, orden); servicios y alquileres facturados como ventas de productos tipo servicio | Propuesta | P6 |
```
