# Contexto del producto

## Visión
SaaS multi-tenant comercializable para ferreterías. Modular, escalable, seguro, configurable. Cada empresa tiene sus propios usuarios, productos, clientes, proveedores, inventarios, ventas, compras y reportes, con **aislamiento estricto** entre empresas.

## Requisitos transversales (multi-tenant)
Múltiples empresas · usuarios, roles y permisos por empresa · sucursales y bodegas · configuración independiente · planes y suscripciones · activación de módulos · auditoría · administración global.

## Módulos y prioridad inicial (ajustar en P0)

| Cód. | Módulo | Fase | Estado | Notas |
|---|---|---|---|---|
| A | Productos e inventarios | 3 | Confirmado | Lotes/vencimientos: NO requisito del MVP; evaluar según tipo de producto |
| B | Importación masiva Excel | 3 | Confirmado | Motor reutilizable; solo `nombre` obligatorio por ahora; flujo: plantilla→carga→previsualización→validación→corrección→confirmación→resumen |
| C | Ventas y POS | 3–4 | Confirmado | Pagos: efectivo, transferencia, tarjeta; modelo extensible a otros medios |
| D | Clientes | 3 | Confirmado | Cartera, crédito, límites |
| E | Proveedores y compras | 3 | Confirmado | Órdenes, recepción, cuentas por pagar |
| F | Cotizaciones | 5 | Confirmado | PDF, correo/WhatsApp, conversión a venta |
| G | Facturación | 4 | Confirmado | Depende del país (**pendiente**) |
| H | Producción de pintura | 4 | Confirmado (estratégico) | Fórmulas, órdenes, costos, rendimientos, lotes solo si hay trazabilidad |
| I | Centros de costos y servicios | 4 | Confirmado | Servicio a domicilio (chapas) y alquiler de herramientas; modelo extensible |
| J | Reportes | 3–5 | Confirmado | Incrementales por módulo |
| K | Compras a proveedores externos | 6 | Futuro | No asumir API disponible |
| L | E-commerce y chatbot | 5 | Confirmado | Chatbot solo con datos reales |

## Datos del negocio por completar en P0
Todo lo que figure aquí como **Pendiente** es una decisión abierta, no un hecho.

- País/s de operación y normativa de facturación electrónica: **Pendiente**
- Número esperado de ferreterías (año 1 / año 3), usuarios por tenant, sucursales por tenant: **Pendiente**
- ¿POS debe funcionar sin internet (offline)?: **Pendiente**
- Hardware POS (lector de código, impresora térmica, caja): **Pendiente**
- Equipo de desarrollo (tamaño, stack que domina): **Pendiente**
- Presupuesto cloud mensual y fecha objetivo del MVP: **Pendiente**
- Modelo de comercialización (precio por plan, por sucursal, por módulo): **Pendiente**
