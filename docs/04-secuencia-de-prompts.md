# Secuencia de prompts

Cada paso es un chat nuevo dentro del Proyecto (o continúa el mismo si es corto). Al cerrar cada paso: pega los ADRs aprobados en `03-registro-decisiones.md`.

**Regla:** no se pasa al siguiente paso sin aprobar el anterior.

| Paso | Objetivo | Salida | Aprobación |
|---|---|---|---|
| P0 | Levantamiento de requerimientos críticos | Datos pendientes resueltos | Tú |
| P1 | Stack tecnológico | ADR de stack | Estructural |
| P2 | Arquitectura y patrones | ADR de arquitectura | Estructural |
| P3 | Multi-tenancy y seguridad | ADR de aislamiento + modelo de seguridad | Estructural |
| P4 | Modelo de datos: núcleo y catálogo | ER + diccionario | Tú |
| P5 | Modelo de datos: comercial | ER + diccionario | Tú |
| P6 | Modelo de datos: producción y centros de costos | ER + diccionario | Tú |
| P7 | Frontend y estructura del proyecto | Árbol de carpetas + componentes | Tú |
| P8 | Infraestructura, pruebas y riesgos | ADRs de despliegue + plan de pruebas | Estructural |
| P9 | Documento de arquitectura consolidado | Documento único + checklist de aprobación | **Puerta final** |
| P10 | Construcción de la base técnica | Repo base funcionando | Tú |
| P11+ | Fases 2 a 6 por módulo | Módulos funcionales | Por módulo |

> Cambio respecto al prompt original: multi-tenancy y seguridad (P3) van **antes** del modelo de datos, porque la estrategia de aislamiento determina cómo se diseñan todas las tablas. El modelo de datos se divide en tres partes para que cada una tenga profundidad.

---

## P0 — Levantamiento de requerimientos críticos
```
Paso P0. Lee 01-contexto-producto.md y revisa los datos marcados como Pendiente.
Formúlame las preguntas que cambiarían significativamente la arquitectura (máx. 8, priorizadas, con la razón de cada una y el impacto de cada posible respuesta). Para las que yo no pueda responder, propón un supuesto razonable y márcalo como Supuesto.
Al final entrega la sección "Datos del negocio" actualizada para pegar en el archivo 01.
No propongas tecnología todavía.
```

## P1 — Stack tecnológico (§5.1)
```
Paso P1. Con los datos de P0 y 03-registro-decisiones.md, compara alternativas para: backend, frontend, app móvil (¿se justifica?), base de datos, caché, colas/async, almacenamiento de archivos, API, autenticación, cloud, contenedores, despliegue, monitoreo y pruebas.
Por cada capa: tabla de 2-3 alternativas (ventajas, desventajas, costo aproximado verificado, mantenimiento, escalamiento). Considera explícitamente el stack que domina mi equipo.
Cierra con el stack recomendado, riesgos y ADRs. No avances al paso P2.
```

## P2 — Arquitectura de software y patrones (§5.2, §5.3)
```
Paso P2. Evalúa monolito modular vs microservicios, hexagonal, Clean Architecture, capas y DDD. Selecciona solo lo que aporte valor y justifica por qué descartas el resto.
Define: capas, módulos de negocio, dependencias permitidas, comunicación entre módulos, transacciones, eventos y procesos asíncronos. Incluye diagrama Mermaid.
Luego evalúa cada patrón (Repository, Unit of Work, DI, Factory, Strategy, Adapter, Domain Events, Specification, State, DTO, CQRS): problema que resuelve, dónde se usa, beneficio, complejidad añadida. Marca "NO usar" los que sean sobreingeniería.
Respeta el stack aprobado en el registro.
```

## P3 — Multi-tenancy y seguridad (§4, §5.7)
```
Paso P3. Compara estrategias de aislamiento (BD por tenant, esquema por tenant, tablas compartidas con tenant_id + RLS/filtros globales, híbrida) en seguridad, costo, migraciones, backups por cliente, rendimiento y operación. Recomienda una y justifica.
Diseña: resolución del tenant en cada request, aislamiento en API/consultas/archivos/caché/colas, planes y activación de módulos, administración global.
Seguridad: autenticación, autorización (roles/permisos), sesiones, protección de API, validación, SQLi/XSS, auditoría, backups/recuperación, protección de archivos.
Incluye una lista de pruebas que demuestren que un tenant no puede ver datos de otro.
```

## P4 — Modelo de datos: núcleo y catálogo (§5.4, parte 1)
```
Paso P4. Diseña el modelo conceptual y lógico para: empresas, planes/suscripciones, usuarios, roles, permisos, sucursales, bodegas, productos, variantes, códigos de barras, existencias y movimientos de inventario, auditoría.
Por tabla: propósito, atributos, PK, FK, cardinalidades, restricciones, índices. Aplica la estrategia multi-tenant aprobada. No crees tablas sin justificarlas.
Entrega diagrama ER en Mermaid, diccionario de datos y estrategia de migraciones.
```

## P5 — Modelo de datos: comercial (§5.4, parte 2)
```
Paso P5. Extiende el modelo para: clientes, proveedores, compras y recepciones, ventas y detalles, pagos (extensible a nuevos medios), caja, créditos y cartera, cotizaciones, facturación.
Mismo formato que P4. Verifica consistencia con las entidades ya aprobadas y señala cualquier cambio necesario sobre ellas (pidiendo validación).
```

## P6 — Modelo de datos: producción y centros de costos (§5.4, parte 3)
```
Paso P6. Extiende el modelo para: materias primas, fórmulas/recetas, órdenes de producción, consumo esperado vs real, costos (MP, mano de obra, indirectos), lotes solo si hay trazabilidad justificada; y centros de costos extensibles con servicios a domicilio y alquiler de herramientas.
Mismo formato que P4. Explica cómo el producto terminado actualiza inventario y cómo se calcula rentabilidad por centro de costos.
```

## P7 — Frontend y estructura del proyecto (§5.5, §5.6)
```
Paso P7. Diseña: arquitectura de componentes (globales, layouts, formularios, tablas, modales, filtros, selectores, búsqueda, notificaciones, dashboards, por módulo), estrategia de diseño reutilizable y comunicación componentes↔servicios↔API.
Define estructura de carpetas, convenciones de nombres, configuración y variables de entorno, manejo de errores, logs, versionamiento, estrategia Git, entornos dev/test/prod y documentación.
Entrega el árbol de carpetas completo.
```

## P8 — Infraestructura, pruebas y riesgos
```
Paso P8. Define: infraestructura y despliegue (CI/CD, contenedores, entornos), monitoreo y logs, estrategia de pruebas (unitarias, integración, e2e, aislamiento multi-tenant, carga), costos mensuales estimados por escenario (verificados), y matriz de riesgos técnicos con mitigación.
```

## P9 — Documento de arquitectura consolidado (puerta final)
```
Paso P9. Consolida todo lo aprobado en un único documento de arquitectura con estas secciones: 1 Visión técnica, 2 Stack, 3 Comparación, 4 Arquitectura, 5 Patrones, 6 Multiempresa, 7 Modelo de datos, 8 Componentes, 9 Carpetas, 10 Seguridad, 11 Pruebas, 12 Infraestructura, 13 Riesgos, 14 Decisiones pendientes.
Detecta contradicciones entre pasos y señálalas. Termina con un checklist de aprobación. Sin código de negocio.
```

## P10 — Construcción de la base técnica (§5.8)
Hazlo en sub-pasos, validando cada uno antes del siguiente:
```
Paso P10.1 — Estructura inicial del repo, configuración de backend/frontend/BD y ambientes. Entrega comandos para ejecutarlo.
Paso P10.2 — Migraciones + aislamiento multi-tenant implementado, con pruebas que lo demuestren.
Paso P10.3 — Autenticación base, roles/permisos, manejo global de errores y logs.
Paso P10.4 — Componentes globales del frontend y pruebas automatizadas en CI.
Paso P10.5 — README de ejecución y checklist de validación de la base.
```

## P11+ — Plantilla para cada módulo (Fases 2 a 6)
```
Módulo [X] (fase [N]). Revisa 03-registro-decisiones.md y el modelo de datos aprobado.
1) Documenta el módulo con la plantilla de 02-convenciones (HU, RF, RN, estados, criterios de aceptación).
2) Señala dependencias y cambios necesarios al modelo (si los hay, pide validación).
3) Espera mi aprobación del diseño.
Después, en un mensaje aparte, implementa en incrementos pequeños con pruebas.
```

**Orden sugerido de módulos:** Fase 2 núcleo (empresas, usuarios, roles, sucursales, bodegas) → Fase 3 (productos/inventario → importación Excel → clientes/proveedores → compras → ventas/POS) → Fase 4 (caja, pagos, facturación, producción, centros de costos) → Fase 5 (cotizaciones, e-commerce, chatbot) → Fase 6 (compras externas, nuevos medios de pago).
