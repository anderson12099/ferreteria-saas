# DIAGNÓSTICO TÉCNICO INICIAL

**Proyecto:** Plataforma SaaS multiempresa para ferreterías (Ferretería 20 de Julio)
**Fecha:** 2026-11-02
**Alcance revisado:** carpeta `Ferreteria_20/` (documentos de gobierno `00`–`04` y repositorio `PROYECTO/`)
**Naturaleza del documento:** diagnóstico. No se modificó ningún archivo existente.

> **Nota sobre los "agentes".** Este diagnóstico aplica los roles del prompt multiagente (Arquitectura, Base de datos, Backend, Frontend, QA, Auditoría, Documentación) como **perspectivas de revisión ejecutadas por un solo asistente**. No se ejecutaron agentes independientes. Toda afirmación sobre pruebas tiene evidencia en la sección 10.

---

## 1. Resumen ejecutivo

**Veredicto: `PROYECTO/` es un prototipo visual generado con Figma Make, no una base de producto.** Es un frontend React de una sola página, sin backend, sin base de datos, sin multiempresa y sin pruebas. Los datos viven en `localStorage` del navegador, las contraseñas se guardan y comparan en texto plano en el cliente y el código de recuperación de contraseña está fijo en el código.

**Recomendación (Propuesta):** conservar el prototipo como **referencia de UX y de identidad visual**, y construir la base del producto desde cero siguiendo la secuencia P0 → P10 ya definida en `04-secuencia-de-prompts.md`. Lo aprovechable es la experiencia de pantallas (login, inventario, historial de ventas, reportes, perfiles), no el código de datos, autenticación ni estado.

| Dimensión | Estado | Comentario |
|---|---|---|
| Funcionalidad de negocio | 🔴 ~5 % del alcance | 4 pantallas con datos simulados; no se puede registrar una venta desde la UI |
| Backend / API | 🔴 Inexistente | — |
| Base de datos | 🔴 Inexistente | `localStorage` del navegador |
| Multiempresa | 🔴 Inexistente | Sin concepto de empresa, sucursal ni bodega |
| Seguridad | 🔴 Crítica | Credenciales en el código, autenticación solo en el cliente |
| Pruebas | 🔴 Ninguna | El chequeo de tipos falla (6 errores) |
| Control de versiones | 🔴 Sin Git | La carpeta no es un repositorio |
| UX / diseño visual | 🟢 Aprovechable | Coherente, con tokens de color y tipografía definidos |
| Documentación de producto | 🟢 Buena base | `00`–`04` definen alcance, convenciones y secuencia; registro de decisiones vacío |

**Siguiente paso recomendado:** **P0 — Levantamiento de requerimientos críticos.** Ninguna decisión de stack ni de arquitectura debe tomarse antes de cerrar P0.

---

## 2. Inventario tecnológico (Confirmado, por inspección)

| Capa | Tecnología | Versión instalada | Observación |
|---|---|---|---|
| Lenguaje | TypeScript | 5.9.3 | `strict: true`, pero el proyecto no compila (ver §7) |
| UI | React / React DOM | 19.3.1 | — |
| Build | Vite | 8.3.5 | Con 4 plugins propietarios de Figma Make en `vite.config.ts` |
| Estilos | Tailwind CSS v4 | 4.3.3 | Importado pero **casi no se usa**: el 95 % del estilo es `style={{...}}` en línea |
| Formateo | oxfmt | ^0.2.0 | — |
| Runtime | Node 22, pnpm 10.34.3 | (`.mise.toml`) | Coexisten `pnpm-lock.yaml` **y** `package-lock.json` |
| Datos | `localStorage` (claves `bs_users`, `bs_products`, `bs_sales`) | — | Sin servidor |
| Plataforma de origen | Figma Make (`.figma/make/*`, `AGENTS.md`) | — | Scripts de despliegue a la nube de Figma |
| Dependencias externas en tiempo de ejecución | Google Fonts, imágenes de Unsplash | — | Requieren internet; no aptas para POS offline |

Dependencias directas: **2 de producción** (react, react-dom) y 8 de desarrollo. No se ejecutó `npm audit` (sin acceso de red desde el entorno de revisión): **no verificado**.

---

## 3. Estructura del repositorio

```
Ferreteria_20/
├── 00-instrucciones-proyecto-arquitecto-saas.md   ← rol del asistente
├── 01-contexto-producto.md                        ← alcance y módulos
├── 02-convenciones-documentacion.md               ← códigos RF/RN/ADR
├── 03-registro-decisiones.md                      ← VACÍO (3 decisiones pendientes)
├── 04-secuencia-de-prompts.md                     ← pasos P0–P11
└── PROYECTO/                                      ← prototipo Figma Make
    ├── .figma/make/        (scripts de la plataforma Figma: dev, deploy, install…)
    ├── AGENTS.md / CLAUDE.md (instrucciones genéricas de Figma Make)
    ├── index.html, vite.config.ts (388 líneas, mayoría plugins Figma)
    ├── package.json, pnpm-lock.yaml, package-lock.json
    ├── node_modules/       (binarios nativos de Windows)
    └── src/
        ├── main.tsx              10   punto de entrada
        ├── App.tsx              369   login + recuperar + restablecer contraseña
        ├── Dashboard.tsx        258   layout con barra lateral
        ├── store.ts             502   tipos + datos semilla + persistencia localStorage
        ├── ParticleCanvas.tsx   129   animación decorativa de fondo
        ├── index.css            252   tokens de tema y clases globales
        └── modules/
            ├── Productos.tsx    216   listado + crear/editar
            ├── Ventas.tsx       155   historial (solo lectura)
            ├── Reportes.tsx     217   KPIs del mes
            └── Perfiles.tsx     281   CRUD de usuarios
```

**Total de código fuente propio:** ~2.400 líneas TS/TSX/CSS. Sin `README`, sin `tests/`, sin `docs/`, sin `.env.example`, sin Git.

---

## 4. Arquitectura actual

```mermaid
flowchart LR
    subgraph Navegador["Navegador (todo ocurre aquí)"]
        App["App.tsx<br/>login / recuperación"] -->|rol admin| Dash["Dashboard.tsx"]
        App -->|rol seller| Vacia["Pantalla 'Sesión iniciada'<br/>(sin funciones)"]
        Dash --> P["Productos"]
        Dash --> V["Ventas (solo lectura)"]
        Dash --> R["Reportes"]
        Dash --> U["Perfiles"]
        P & V & R & U & App --> S["store.ts<br/>singleton + pub/sub"]
        S <--> LS[("localStorage<br/>usuarios, productos, ventas")]
    end
    CDN["Google Fonts / Unsplash"] -.-> Navegador
```

**Características:**
- **Patrón:** SPA monolítica de cliente. Un `Store` singleton con suscriptores (pub/sub manual) actúa como capa de datos.
- **Navegación:** estado local (`useState`), sin enrutador ni URLs. Recargar la página cierra la sesión.
- **Autorización:** un `if (role === 'admin')` en `App.tsx`. El rol "Vendedor" inicia sesión y ve una pantalla vacía.
- **Separación de responsabilidades:** inexistente. Cada pantalla mezcla UI, validación, formato y reglas.
- **Componentes reutilizables:** prácticamente ninguno. `Field` está duplicado en dos archivos; `fmt()` (formato de moneda) está duplicado en tres.

---

## 5. Modelo de datos actual

```mermaid
erDiagram
    USER {
        string id
        string name
        string email
        string password "TEXTO PLANO"
        enum role "admin | seller"
        string createdAt
    }
    PRODUCT {
        string id
        string name
        number value "precio, sin moneda ni impuesto"
        string category "texto libre fijo en código"
        number stock "un solo número, sin bodega"
        string createdAt
    }
    SALE {
        string id
        string date
        string seller "NOMBRE, no id de usuario"
        number total
        enum type "cash | transfer | refund"
        string note
    }
    SALE_ITEM {
        string productId
        string productName "copia"
        number qty
        number unitValue
    }
    SALE ||--|{ SALE_ITEM : contiene
    SALE_ITEM }o..|| PRODUCT : "referencia débil"
```

**Problemas del modelo (relevantes para P4/P5, no para corregir aquí):**

| # | Hallazgo | Consecuencia |
|---|---|---|
| D1 | No existe empresa (tenant), sucursal ni bodega | Incompatible con el objetivo multiempresa |
| D2 | `Sale.seller` guarda el nombre, no el id del usuario | Datos semilla ya inconsistentes ("Carlos mendosa" vs "Carlos Mendoza") |
| D3 | `type` mezcla **medio de pago** (efectivo, transferencia) con **tipo de transacción** (reembolso) | No soporta pagos mixtos ni tarjetas; un reembolso no sabe cómo se devolvió el dinero |
| D4 | Vender o reembolsar **no mueve inventario** | El stock nunca refleja las ventas |
| D5 | No hay movimientos de inventario, solo un número | Sin trazabilidad ni kardex |
| D6 | Sin código de barras, SKU, unidad de medida, costo ni impuestos | Insuficiente para POS y facturación |
| D7 | Categorías fijas en el código | No configurables por empresa |
| D8 | Moneda/locale **Chile (`es-CL`, CLP)** | Contradice la normativa pendiente de definir (ver §13, P0) |
| D9 | IDs basados en `Date.now()` | Colisiones posibles; no aptos para sincronización |

---

## 6. Módulos existentes frente al alcance (`01-contexto-producto.md`)

| Cód. | Módulo objetivo | Estado en prototipo | Detalle |
|---|---|---|---|
| A | Productos e inventarios | 🟡 Maqueta | Listar, buscar, crear y editar. Alertas de stock bajo (umbral fijo 15). Sin bodegas ni movimientos |
| B | Importación Excel | 🔴 No existe | — |
| C | Ventas y POS | 🟠 Solo historial | **No hay pantalla para registrar ventas**; `store.addSale()` no se llama desde ninguna parte |
| D | Clientes | 🔴 No existe | — |
| E | Proveedores y compras | 🔴 No existe | — |
| F | Cotizaciones | 🔴 No existe | — |
| G | Facturación | 🔴 No existe | — |
| H | Producción de pintura | 🔴 No existe | — |
| I | Centros de costos / servicios | 🔴 No existe | — |
| J | Reportes | 🟡 Maqueta | KPIs del mes, efectivo vs transferencia, producto más vendido, ranking de vendedores |
| K | Compras externas | 🔴 No existe | (Futuro) |
| L | E-commerce y chatbot | 🔴 No existe | — |
| TEN | Multiempresa, planes, suscripciones | 🔴 No existe | — |
| SEG | Usuarios y roles | 🟠 Maqueta insegura | CRUD con 2 roles fijos; sin permisos granulares |

---

## 7. Calidad del código

| Severidad | Hallazgo | Evidencia |
|---|---|---|
| ALTO | **El proyecto no pasa el chequeo de tipos.** Vite compila igual porque no verifica tipos, así que el error pasa desapercibido | `tsc --noEmit` → 6 errores en `store.ts` (línea 410: `listeners: () => void[]` en vez de `(() => void)[]`) |
| ALTO | El restablecimiento de contraseña **no guarda la nueva contraseña**; solo muestra "¡Contraseña actualizada!" | `App.tsx`, `handleResetPassword` no llama al store |
| MEDIO | Estilos en línea masivos (`style={{…}}`) pese a tener Tailwind | Dificulta tema, consistencia y mantenimiento |
| MEDIO | Lógica de negocio dentro de componentes (totales, filtros, ranking) | Imposible de probar unitariamente o reutilizar en backend |
| MEDIO | Duplicación: `Field` ×2, `fmt` ×3, iconos SVG repetidos | — |
| MEDIO | Doble gestor de paquetes (`pnpm-lock.yaml` + `package-lock.json`) | Instalaciones no reproducibles |
| BAJO | `Ventas.tsx` re-suscribe al store en cada cambio (`useEffect` depende de `sales`) | Funciona, pero es ineficiente y propenso a errores |
| BAJO | Se puede eliminar el último administrador o a uno mismo | Bloqueo de la cuenta |
| BAJO | Marca "Business Syntax · Enterprise Platform" en lugar de la marca del producto | — |
| INFO | `vite.config.ts` acoplado a Figma Make (4 plugins, variables `FIGMA_*`) | Debe retirarse si el código sale de Figma |

---

## 8. Seguridad (perspectiva Auditor)

| Severidad | Hallazgo | Riesgo | Acción recomendada |
|---|---|---|---|
| **CRÍTICO** | **Credenciales en el código fuente**: 3 usuarios con correo y contraseña en texto plano en `store.ts`, uno de ellos un correo personal real | Si el prototipo se publicó con el script `deploy` de Figma Make, cualquiera puede leerlas en el JavaScript descargado | **Si esa contraseña se usa en otro servicio, cámbiala ya.** Verificar si existe una publicación activa en Figma y despublicarla o quitar los datos semilla |
| **CRÍTICO** | Autenticación 100 % en el cliente | Cualquiera puede editar `localStorage` y entrar como administrador | Autenticación en servidor (P3) |
| **CRÍTICO** | Contraseñas en texto plano en `localStorage` | Robo trivial desde el navegador | Hash en servidor (P3) |
| ALTO | Código de recuperación fijo (`482916`) y **mostrado en pantalla** | Recuperación de cuenta sin control | Flujo real con token de un solo uso y expiración |
| ALTO | Mensajes distintos para "correo no existe" y "contraseña incorrecta" | Permite enumerar cuentas | Mensaje genérico |
| MEDIO | Textos de interfaz afirman "Cifrado AES-256" y "verificación en dos pasos" que no existen | Afirmación falsa ante clientes | Retirar hasta que sea cierto |
| MEDIO | La contraseña existente se precarga en el formulario de edición de usuario | Exposición a terceros con acceso a la pantalla | No devolver contraseñas nunca |
| BAJO | Recursos de terceros (Google Fonts, Unsplash) sin control | Privacidad y disponibilidad | Servir localmente |

**Aislamiento multiempresa:** no aplica todavía (no existe el concepto). Es la principal brecha estructural.

---

## 9. Infraestructura

- **Confirmado:** no hay backend, contenedores, CI/CD, ambientes, variables de entorno, logs, monitoreo ni backups.
- El único despliegue disponible es `.figma/make/deploy` (`pnpm run build` + `figma make deploy`), que publica un sitio estático en la infraestructura de Figma.
- **Supuesto:** el prototipo pudo haberse publicado en Figma; no es verificable desde aquí. `site.json` tiene `robots.index: false`, lo que evita la indexación pero **no** el acceso.
- `node_modules/` contiene binarios nativos de Windows (`lightningcss-win32-x64-msvc`); el proyecto se instaló en tu PC.

---

## 10. Testing (perspectiva QA) — evidencia real

| Prueba | Resultado |
|---|---|
| Pruebas unitarias / integración / e2e | **No existen** (0 archivos de prueba, sin framework instalado) |
| Chequeo de tipos `tsc --noEmit -p .` (Node 22.23.4, TypeScript 5.9.3) | ❌ **6 errores** en `src/store.ts` |
| `vite build` | No ejecutado (dependencias nativas instaladas para Windows; el entorno de revisión es Linux) |
| `npm audit` | No ejecutado (sin acceso de red) |
| Revisión manual de flujos | Realizada por lectura de código; hallazgos en §7 y §8 |

---

## 11. Deuda técnica

Dado que se recomienda **no evolucionar este código hacia producción**, la deuda técnica relevante no es "qué refactorizar" sino **qué no arrastrar** al nuevo proyecto:

1. Datos y autenticación en el cliente.
2. Modelo de datos sin tenant, sin bodegas y sin movimientos.
3. Medio de pago mezclado con tipo de transacción.
4. Estilos en línea en lugar de un sistema de componentes.
5. Lógica de negocio dentro de los componentes visuales.
6. Dependencia de la plataforma Figma Make (configuración y despliegue).
7. Locale y moneda de Chile fijos en el código.

---

## 12. Riesgos

| ID | Riesgo | Prob. | Impacto | Mitigación |
|---|---|---|---|---|
| R1 | Credenciales personales expuestas si el prototipo está publicado | Media | Alto | Revisar Figma, cambiar contraseña, retirar semilla |
| R2 | Tomar el prototipo como "70 % hecho" y construir encima | Alta | Alto | Este diagnóstico: el prototipo es referencia UX |
| R3 | Pérdida de trabajo por no tener Git | Alta | Medio | Inicializar repositorio antes de P10 (o ya, para los documentos) |
| R4 | Decidir stack o arquitectura con datos de negocio pendientes (país, offline, escala) | Media | Alto | Cerrar P0 primero |
| R5 | Normativa de facturación electrónica desconocida | Alta | Alto | Definir país en P0 y verificar normativa vigente en P1 |
| R6 | Dos fuentes de instrucciones (prompt multiagente vs `00`–`04`) con órdenes de trabajo distintos | Media | Medio | Ver §13.3: integrar el prompt multiagente dentro de la secuencia P0–P11 |

---

## 13. Brechas frente al producto objetivo y recomendaciones

### 13.1 Qué conservar, corregir, construir

| Acción | Elemento |
|---|---|
| **Mantener (como referencia)** | Flujos y maquetas de: login/recuperación, inventario, historial de ventas, reportes, perfiles. Paleta y tipografía (`index.css` → tokens `@theme`). Indicadores de stock bajo/crítico. KPIs de reportes |
| **Corregir (solo si el prototipo se sigue usando como demo)** | Retirar credenciales reales de la semilla; quitar textos falsos de seguridad; arreglar el error de tipos |
| **Reemplazar** | `store.ts` (persistencia, auth), modelo de datos, navegación sin rutas, estilos en línea |
| **Construir** | Todo el backend, base de datos, multiempresa, seguridad, POS, y los módulos B, D–L |
| **Documentar** | Datos de negocio pendientes (P0) y todas las decisiones de P1–P9 |

### 13.2 Datos que el código revela y deben validarse en P0
- **País y moneda:** el código usa Chile (CLP). El nombre "20 de Julio" sugiere Colombia (barrio de Bogotá). **Supuesto a confirmar.** Cambia moneda, impuestos y el proveedor de facturación electrónica.
- **Roles:** el prototipo solo tiene Administrador y Vendedor. ¿Hay cajero, bodeguero, contador, supervisor?
- **Medios de pago:** el prototipo solo tiene efectivo y transferencia; `01` incluye tarjeta.
- **Reembolsos:** existen en el prototipo con "motivo". ¿Requieren aprobación? ¿Devuelven al inventario?

### 13.3 Cómo encaja el prompt multiagente con la secuencia aprobada
El prompt multiagente es útil como **modelo de roles y quality gates**, pero su orden ("definir arquitectura objetivo" → "crear agentes" → "infraestructura") se superpone con `04-secuencia-de-prompts.md`. Recomendación (**Propuesta**):

- Mantener `04` como **la** secuencia de trabajo (es más granular y pone multiempresa antes del modelo de datos, que es lo correcto).
- Usar los roles del prompt multiagente como **revisores** de cada paso: p. ej., en P3 el rol Auditor revisa el modelo de aislamiento; en P4–P6 el rol BD; en P10+ QA y Auditor como gates.
- Los quality gates (Gate 1–7) aplican a partir de **P11** (módulos), no a los pasos de diseño.
- El prompt recomienda "ChatGPT Work" para coordinación: es una decisión de herramientas tuya; no afecta la arquitectura del producto.

### 13.4 Documentos de gobierno solicitados — propuesta, no creados
No se crearon vacíos para no generar documentos sin contenido ni anticipar decisiones. Cada uno nace del paso que lo llena:

| Documento | Se produce en | Fuente |
|---|---|---|
| `PROJECT_ROADMAP.md` | Cierre de P0 | Secuencia `04` + fechas objetivo |
| `ARCHITECTURE.md` | P1–P2 (consolidado en P9) | ADR de stack y arquitectura |
| `SECURITY_GUIDELINES.md` | P3 | ADR de aislamiento y seguridad |
| `DATABASE_DESIGN.md` | P4–P6 | ER + diccionario |
| `DEVELOPMENT_GUIDELINES.md` | P7 | Estructura, convenciones, Git |
| `TESTING_STRATEGY.md` | P8 | Plan de pruebas |
| `API_CONTRACTS.md` | P10 | Contratos reales del backend |
| `ADR/` | Desde P1 | Hoy vive en `03-registro-decisiones.md`; se separa en archivos cuando haya > 10 ADR |

---

## 14. Roadmap técnico

```mermaid
flowchart LR
    D["✅ Diagnóstico<br/>(este documento)"] --> P0["P0<br/>Requerimientos críticos"]
    P0 --> P1["P1<br/>Stack"] --> P2["P2<br/>Arquitectura"] --> P3["P3<br/>Multiempresa + seguridad"]
    P3 --> P4["P4–P6<br/>Modelo de datos"] --> P7["P7<br/>Frontend y carpetas"] --> P8["P8<br/>Infra + pruebas"]
    P8 --> P9{{"P9<br/>Puerta final"}} --> P10["P10<br/>Base técnica"] --> P11["P11+<br/>Módulos con quality gates"]
```

| Orden | Paso | Entregable | Usa el prototipo |
|---|---|---|---|
| 0 | Acción inmediata (fuera de secuencia) | Cambiar contraseña expuesta si se reutiliza; revisar publicación en Figma; `git init` de la carpeta de documentos | — |
| 1 | P0 | Datos de negocio resueltos (país, offline, escala, hardware, equipo, presupuesto, comercialización) | Validar roles, pagos y reembolsos vistos en el prototipo |
| 2 | P1 | ADR de stack | React + TS + Vite es un **candidato** (ya conocido), no una decisión |
| 3 | P2–P3 | ADR de arquitectura y de aislamiento | — |
| 4 | P4–P6 | Modelo de datos | Corrige D1–D9 |
| 5 | P7 | Árbol de carpetas y componentes | Reutiliza tokens visuales y flujos de pantallas |
| 6 | P8–P9 | Infraestructura, pruebas, documento consolidado | — |
| 7 | P10 | Repo base funcionando | — |
| 8 | P11+ | Módulos: núcleo → productos → importación → clientes/proveedores → compras → POS → … | Maquetas como referencia de UX |

---

## 15. Bloque para `03-registro-decisiones.md`

```markdown
### ADR-000 — Tratamiento del prototipo existente (Figma Make)
- Estado: Propuesta
- Contexto: PROYECTO/ es un prototipo React generado con Figma Make: sin backend, sin base de datos,
  sin multiempresa, con autenticación y datos en localStorage, credenciales en el código y sin pruebas.
- Alternativas evaluadas: (a) evolucionar el prototipo hacia producción; (b) descartarlo;
  (c) conservarlo como referencia UX y construir la base desde cero según P0–P10.
- Decisión: (c).
- Consecuencias (+): no se arrastra deuda de seguridad ni de modelo; se conserva el trabajo de diseño.
  (−): el código del prototipo no se reutiliza directamente.
- Riesgos y mitigación: percepción de "volver a empezar" → los flujos y estilos se reutilizan en P7.
- Fecha de aprobación: (pendiente)
```

**Supuestos nuevos**
- El prototipo es referencia de UX, no base de código. *(Supuesto hasta aprobar ADR-000)*
- País de operación probable: Colombia. *(Supuesto — confirmar en P0; el código usa Chile)*

**Decisiones pendientes (se suman a las existentes)**
- Si el prototipo se mantiene como demo comercial mientras se construye el producto.
- Roles de usuario reales del negocio.
- Integración del prompt multiagente con la secuencia `04` (ver §13.3).

**Qué debes aprobar para pasar a P0**
1. ADR-000 (tratamiento del prototipo).
2. Que la secuencia `04` siga siendo el orden de trabajo, con los roles multiagente como revisores.
