# P3 — Multiempresa y seguridad

**Proyecto:** Plataforma SaaS multiempresa para ferreterías
**Fecha:** 2026-11-02 · **Estado:** Aprobado (2026-11-02)
**Respeta:** ADR-000 a ADR-016 (`03-registro-decisiones.md`)

> Verificado en la sesión: opciones de conexión de Supabase, roles que saltan RLS en Supabase, desactivación de la Data API y la lista de países adecuados de la SIC. Las fuentes están al final. Lo legal es orientativo: no soy abogado.


> **Revisión 2026-11-02 (P8):** el backend corre en Vercel Functions (varias instancias que se encienden y apagan). La conexión a Supabase pasa a usar el **pooler en modo transacción**, y la empresa activa se fija **dentro de cada transacción** con `set_config('app.tenant_id', tid, true)`. Esto reemplaza lo dicho en §5 sobre "nunca modo transacción" y el interceptor al abrir la conexión. ADR-019 revisado en `03-registro-decisiones.md`.
---

## 1. Recomendación

**Tablas compartidas con `tenant_id` en todas las tablas del negocio, con dos barreras independientes:**
1. **Filtro global de EF Core**: cada consulta lleva `WHERE tenant_id = <empresa actual>` sin que el desarrollador lo escriba.
2. **Row-Level Security de PostgreSQL**: aunque el código tenga un error o alguien escriba SQL a mano, la base de datos solo devuelve filas de la empresa fijada en la conexión.

La empresa activa **se toma de la sesión autenticada**, nunca de un parámetro que envíe el navegador.

**Por qué:** es la única estrategia compatible con un esquema por módulo (ADR-013), con un costo de infraestructura fijo (ADR-006), con migraciones únicas y con la operación de una sola persona. RLS compensa su principal debilidad: que un solo olvido en el código exponga datos de otra empresa.

---

## 2. Estrategias de aislamiento

| Criterio | BD por empresa | Esquema por empresa | **Tablas compartidas + `tenant_id` + filtro + RLS** | Híbrida |
|---|---|---|---|---|
| Seguridad del aislamiento | Máxima (física) | Alta | **Alta con dos barreras** (aplicación + base de datos) | Variable |
| Costo con 50 empresas | 1 base de datos por empresa: en Supabase, una instancia de cómputo adicional por proyecto | 1 BD | **1 BD** | Mixto |
| Compatible con esquema por módulo (ADR-013) | Sí | **No**: habría que multiplicar esquemas (módulos × empresas) | **Sí** | Parcial |
| Migraciones | N ejecuciones, riesgo de versiones distintas | N esquemas | **1 ejecución** | Dos procesos |
| Copia y restauración de una sola empresa | Trivial | Fácil | Requiere procedimiento (restaurar en temporal y extraer por `tenant_id`) | Depende |
| Rendimiento | Aislado | Bueno hasta cientos de esquemas | Bueno con índices que empiecen por `tenant_id` | — |
| Reportes globales de la plataforma | Difícil | Difícil | Fácil | Mixto |
| Operación para 1 persona | Muy alta | Alta | **Baja** | Alta |

**Decisión propuesta:** tablas compartidas. *Futuro:* si una cadena grande exige una base de datos dedicada, el `tenant_id` permite moverla sin rediseñar (modelo híbrido). No se construye ahora.

### Reglas obligatorias del modelo de datos (aplican en P4–P6)

1. Toda tabla del negocio tiene `tenant_id uuid NOT NULL`. Excepciones explícitas: catálogos de la plataforma (planes, módulos, países) y el registro de empresas.
2. **Llaves foráneas compuestas con `tenant_id`**: una venta solo puede referenciar un producto de la misma empresa. Ejemplo: `(tenant_id, producto_id) → inv.producto(tenant_id, id)`. Es una tercera barrera, a nivel de integridad.
3. Los índices y restricciones únicas empiezan por `tenant_id`. Ejemplo: código de barras único **por empresa**, no global.
4. Identificadores UUID v7, generados en la aplicación (necesario además para el POS offline, ADR-015).

---

## 3. Resolución de la empresa en cada petición

**Modelo de identidad (Propuesta):** el usuario es global (un correo, una contraseña) y tiene **membresías** en una o más empresas, cada una con sus roles y sucursales. Así se cubre al dueño de dos ferreterías o a un contador externo sin duplicar cuentas.

```mermaid
sequenceDiagram
    participant N as Navegador
    participant M as Middleware .NET
    participant H as Handler del módulo
    participant DB as PostgreSQL
    N->>M: Petición con cookie de sesión
    M->>M: Valida la cookie → usuario + empresa activa (claim "tid") + permisos
    M->>M: Verifica que la membresía siga activa y el módulo esté contratado
    M->>H: TenantContext (empresa, usuario, sucursales permitidas)
    H->>DB: Abre la conexión → set_config('app.tenant_id', tid)
    H->>DB: Consulta EF Core con filtro global tenant_id = tid
    DB-->>H: RLS solo devuelve filas de tid
```

- **Inicio de sesión:** con una sola empresa entra directo. Con varias, elige una, y esa es la empresa activa de la sesión. Cambiar de empresa emite una sesión nueva.
- **Nunca** se acepta la empresa desde la URL, un encabezado o el cuerpo de la petición. Las rutas no llevan `tenantId`.
- **Sin empresa activa → 403.** Los endpoints de negocio exigen un `TenantContext` válido.
- *Futuro:* subdominio por ferretería (`ferreteria20.dominio.com`) solo como marca, nunca como fuente de autorización.

---

## 4. Aislamiento por capa

| Capa | Cómo se aísla |
|---|---|
| **API** | Middleware de contexto obligatorio. Pruebas automáticas que recorren todos los endpoints y exigen autenticación y empresa |
| **Consultas (EF Core)** | Filtro global por `tenant_id`. `IgnoreQueryFilters()` está prohibido fuera del módulo de administración de la plataforma, y una prueba de arquitectura lo verifica. Al insertar, `tenant_id` se asigna automáticamente desde el contexto (interceptor) y no se acepta del cliente |
| **Base de datos (RLS)** | Política en cada tabla: `tenant_id = nullif(current_setting('app.tenant_id', true), '')::uuid`. **Si la variable no está fijada, no se devuelve ninguna fila** |
| **Conexión a Supabase** | Ver §5: rol propio sin `bypassrls` y conexión directa o pooler en modo sesión |
| **Archivos (Supabase Storage)** | Bucket privado. El backend construye la ruta `/{tenant_id}/...`; el cliente nunca la envía. Descarga con URL firmada de pocos minutos, emitida solo después de autorizar |
| **Caché (`IMemoryCache`)** | Toda clave lleva prefijo `t:{tenant_id}:`, mediante un envoltorio que lo exige |
| **Outbox y trabajos** | Cada mensaje guarda `tenant_id`. El procesador fija el contexto de esa empresa antes de ejecutar, igual que una petición |
| **Logs** | `tenant_id`, usuario y caja en cada evento. Nunca contraseñas, tokens ni documentos completos de clientes |
| **POS offline** | La cola local se identifica por empresa y caja. Al sincronizar, el servidor verifica que la caja pertenezca a la empresa de la sesión; una venta de otra empresa se rechaza aunque venga del mismo equipo |
| **Sucursales** | Es autorización, no aislamiento: el usuario solo opera y consulta las sucursales asignadas en su membresía (filtro en la aplicación, sin RLS) |

---

## 5. Conexión segura a Supabase (verificado)

| Hallazgo | Consecuencia de diseño |
|---|---|
| En Supabase el rol `postgres` y el rol `service_role` tienen **`bypassrls`** | La aplicación **no** se conecta con ninguno de ellos. Se crea un rol `app_runtime` **sin `bypassrls`**, con permisos mínimos (SELECT/INSERT/UPDATE/DELETE sobre las tablas de negocio, solo INSERT sobre auditoría). Las migraciones sí corren con el rol propietario |
| En el pooler en **modo transacción** (puerto 6543), los `SET` de sesión no persisten entre transacciones | **No usar modo transacción.** El App Service es un servidor persistente: usar **conexión directa** (IPv6, o IPv4 con complemento pago) o **pooler en modo sesión** (puerto 5432, IPv4 en todos los planes) |
| La Data API (REST automático) se puede **desactivar por completo** desde el panel, y entonces ningún endpoint automático responde | Desactivarla al crear el proyecto (refuerza ADR-006). Verificarlo en la lista de chequeo de P10 |

**Fijación del contexto:** un interceptor de conexión de EF Core ejecuta `set_config('app.tenant_id', <tid>, false)` cada vez que se abre una conexión del pool, y Npgsql restablece el estado al devolverla. **Prueba obligatoria:** dos peticiones seguidas de empresas distintas sobre la misma conexión física no se ven entre sí.

> Pendiente de verificar en P10.1: que el pooler de Supabase en modo sesión acepte el rol propio `app_runtime`. Plan B: conexión directa con el complemento IPv4.

---

## 6. Planes, suscripciones y módulos

| Elemento | Propuesta |
|---|---|
| Datos | `plataforma.plan`, `plataforma.empresa` (estado: prueba, activa, suspendida, cancelada), `plataforma.suscripcion`, `plataforma.empresa_modulo` (módulos habilitados y límites: sucursales, usuarios) |
| Control en el backend | Filtro por grupo de endpoints `RequiereModulo("POS")`, con caché por empresa de 5 minutos |
| Control en Angular | Guardas de ruta y menú según los módulos habilitados. **Solo es comodidad visual; la seguridad está en el backend** |
| Empresa suspendida | Solo lectura y exportación de sus datos; la venta se bloquea con un mensaje claro. Las ventas offline pendientes **sí se aceptan** para no perder datos |
| Cobro de suscripciones | *Futuro*: manual al inicio; pasarela de pagos cuando haya varios clientes (fase 6) |

---

## 7. Administración global de la plataforma

- Área de administración dentro de la misma aplicación, con rol **`PlatformAdmin`** separado de los roles de cada empresa y **MFA obligatorio**.
- Puede listar empresas, planes y suscripciones, que son tablas de la plataforma sin RLS.
- **No ve datos de negocio de una empresa por defecto.** Para dar soporte, abre un **acceso de soporte**: elige la empresa, escribe un motivo y obtiene una sesión con vigencia máxima (por ejemplo 60 minutos), en modo solo lectura salvo que se autorice escritura. Todo queda en auditoría, y el administrador de la empresa puede ver esos accesos.
- No existe un "modo dios" que salte RLS desde la aplicación.

---

## 8. Seguridad

### 8.1 Autenticación y sesiones (ADR-007)

| Aspecto | Propuesta |
|---|---|
| Contraseñas | ASP.NET Core Identity (hash estándar del framework). Mínimo 10 caracteres, sin reglas de composición forzadas; bloqueo temporal tras 5 intentos fallidos |
| MFA | Obligatorio para `PlatformAdmin`; opcional para administradores de empresa (aplicación autenticadora) |
| Cookie | `HttpOnly`, `Secure`, `SameSite=Lax`, mismo dominio (Vercel reenvía `/api/*`, ADR-006) |
| Duración | Expiración deslizante de 12 h y absoluta de 7 días. Revalidación periódica del sello de seguridad: desactivar un usuario o cambiar su contraseña cierra sus sesiones |
| CSRF | Antiforgery de ASP.NET con encabezado `X-XSRF-TOKEN`, que Angular `HttpClient` envía de forma nativa |
| Recuperación de contraseña | Token de un solo uso con vencimiento, enviado por correo. Mismo mensaje exista o no la cuenta, para no permitir enumerar usuarios |
| POS offline | La caja sigue vendiendo aunque la sesión expire sin internet. Antes de sincronizar se exige iniciar sesión, y las ventas permanecen en la cola |

### 8.2 Autorización

- **Permisos granulares** con formato `modulo.recurso.accion` (por ejemplo `inv.productos.editar`, `pos.caja.cerrar`, `pos.ventas.anular`) y **roles por empresa** que agrupan permisos. Cada empresa puede crear los suyos.
- Para CFG (ADR-064), `cfg.marca.ver` permite consultar la marca de la empresa activa y `cfg.marca.gestionar` permite actualizarla. Los roles iniciales reciben lectura; solo Administrador recibe gestión. La API deriva el tenant de la sesión y exige el permiso de gestión al escribir.
- **Plantillas de roles iniciales (Confirmado):** Administrador, General y Cajero (detalle en P4 §4.2; Bodeguero eliminado).
- Políticas de ASP.NET por endpoint. Ningún endpoint sin política explícita: una prueba automática lo verifica.
- **Alcance por sucursal** en la membresía (§4).

### 8.3 Protección de la API y de las entradas

| Riesgo | Control |
|---|---|
| Fuerza bruta y abuso | Limitación de tasa integrada en .NET: inicio de sesión, recuperación de contraseña, sincronización del POS e importaciones |
| Inyección SQL | Solo EF Core parametrizado. SQL manual únicamente con interpolación parametrizada (`FromSql` con interpolación); concatenar cadenas está prohibido y se revisa en el código |
| XSS | Escapado automático de Angular; prohibido usar `bypassSecurityTrust*`; Content-Security-Policy estricta (`default-src 'self'`) |
| Encabezados | HSTS, `X-Content-Type-Options`, `frame-ancestors 'none'`, `Referrer-Policy` |
| Validación | FluentValidation en cada request; límites de tamaño por endpoint |
| Archivos Excel (IMP) | Tamaño máximo, verificar que sea un .xlsx real (no por la extensión), límite de filas y de descompresión (un .xlsx es un ZIP), **nunca evaluar fórmulas** |
| Exportaciones a Excel/CSV | Neutralizar celdas que empiecen por `=`, `+`, `-` o `@` (inyección de fórmulas) |
| Secretos | Configuración del App Service y secretos de GitHub Actions; **nunca en el repositorio** (`.env` ignorado) |

### 8.4 Auditoría

- Tabla `seg.auditoria` **solo de inserción**: el rol `app_runtime` no tiene permisos de UPDATE ni DELETE sobre ella.
- Se registra automáticamente (interceptor de EF Core) en las entidades sensibles: precios, ajustes de inventario, anulaciones, aperturas y cierres de caja con diferencias, usuarios, roles, permisos y configuración de la empresa.
- También se registran eventos de seguridad: inicios de sesión exitosos y fallidos, cambios de contraseña y accesos de soporte.
- Cada registro guarda empresa, usuario, fecha y hora, entidad, acción, valores anteriores y nuevos, IP y caja.

### 8.5 Marca visual por empresa (ADR-064)

- La marca de CFG es información de negocio por tenant: la tabla lleva RLS forzado y política de aislamiento; el `tenant_id` se toma del contexto autenticado, nunca del cuerpo del cliente.
- El logotipo se guarda en Storage privado, con una clave opaca bajo el prefijo del tenant. La API valida formato y tamaño; no se persisten URLs públicas ni se expone una credencial de Storage al navegador.
- Los colores se validan como tokens semánticos permitidos y deben conservar contraste accesible. La configuración no admite CSS arbitrario ni puede modificar permisos.
- Los cambios se registran en la auditoría existente. Restablecer valores equivale a quitar la personalización y volver a los tokens predeterminados.

### 8.6 Copias de seguridad y recuperación

| Capa | Propuesta |
|---|---|
| Copias diarias | Supabase Pro: diarias, 7 días de retención |
| Copia independiente | `pg_dump` semanal, cifrado, guardado **fuera de Supabase** con 8 semanas de retención. Protege si se pierde el acceso a la cuenta del proveedor |
| Objetivos (Propuesta) | Pérdida máxima de datos: 24 h. Tiempo máximo de restauración: 4 h |
| Restaurar una sola empresa | Restaurar en una base temporal y copiar solo las filas de esa empresa por `tenant_id`. **Procedimiento documentado y probado antes de producción** |
| Simulacro | Restauración de prueba trimestral |
| Exportación por empresa | Exportación completa de los datos de una empresa (portabilidad y fin de contrato) |
| *Futuro* | Recuperación a un punto en el tiempo (PITR) de Supabase cuando el volumen de clientes lo justifique (USD 100/mes por 7 días según la página de precios) |

### 8.7 Dispositivo del POS

- IndexedDB **no está cifrado**. Solo se guarda el catálogo y las ventas pendientes; en el MVP, las ventas de contado no requieren datos personales del cliente.
- Cada caja se registra en un equipo y queda vinculada a una sucursal. Sincronizar exige un usuario con permiso sobre esa caja.
- Cerrar sesión no borra las ventas pendientes. Avisa si hay pendientes y las conserva para el siguiente usuario autorizado de la misma empresa.

---

## 9. Datos personales (Ley 1581 de 2012) — orientativo

- **Roles:** cada ferretería es **responsable** de los datos de sus clientes; la plataforma (tú) es **encargada** del tratamiento. Se necesita un **contrato de transmisión de datos** con cada empresa cliente, una política de tratamiento y el aviso de privacidad.
- **Región del servidor:** según la Circular Externa 005 de 2017 de la SIC, **Estados Unidos** está en la lista de países con nivel adecuado de protección. **Propuesta:** alojar Supabase y Azure en una región de EE. UU. (este) y no en otras regiones sin confirmar su estatus. En 2026 la SIC además publicó cláusulas contractuales modelo como mecanismo complementario.
- **Validar con un abogado** antes de vender a la primera ferretería externa: contratos con los clientes, acuerdos de tratamiento de datos de Supabase, Azure y Vercel, y obligaciones de registro.

---

## 10. Pruebas que demuestran que una empresa no ve datos de otra

Todas corren en CI con **Testcontainers (PostgreSQL real)**, conectándose con el rol `app_runtime`, y con dos empresas de prueba: A y B.

| # | Prueba | Resultado esperado |
|---|---|---|
| T1 | Usuario de A lista productos | Solo productos de A |
| T2 | Usuario de A pide por id un producto de B | 404 (no 403: no revela que existe) |
| T3 | Usuario de A intenta editar o eliminar un recurso de B por id | 404 y sin cambios en la base de datos |
| T4 | Usuario de A crea un producto enviando `tenant_id = B` en el cuerpo | Se guarda en A; el valor enviado se ignora |
| T5 | Venta de A que referencia un producto de B | Rechazada por la llave foránea compuesta |
| T6 | Consulta SQL directa con `app_runtime` **sin** fijar `app.tenant_id` | 0 filas en todas las tablas de negocio |
| T7 | Consulta SQL directa con `app.tenant_id = A` | Solo filas de A (RLS funciona sin EF Core) |
| T8 | Dos peticiones consecutivas (A y luego B) sobre la misma conexión del pool | B no ve datos de A |
| T9 | Sincronizar un lote POS de una caja de B con sesión de A | Ventas rechazadas; nada se guarda |
| T10 | Pedir la URL firmada de un archivo de B | 404 |
| T11 | Trabajo del outbox de A | Se ejecuta con el contexto de A; no ve datos de B |
| T12 | Reportes de A | Totales solo con datos de A |
| T13 | Recorrido de todos los endpoints sin sesión o sin empresa activa | 401 o 403 en todos, salvo la lista blanca pública (login, recuperación) |
| T14 | Prueba de arquitectura | Ninguna llamada a `IgnoreQueryFilters()` fuera del módulo de plataforma; todas las tablas de negocio tienen `tenant_id`, RLS habilitado y política |
| T15 | Usuario con membresía en A y B, sesión activa en A | Solo ve A hasta que cambie de empresa |
| T16 | Caché: misma clave lógica en A y B | Valores distintos; nunca se cruzan |

---

## 11. Riesgos

| ID | Riesgo | Mitigación |
|---|---|---|
| R-P3-1 | Un error del código omite el filtro de empresa | Segunda barrera RLS + pruebas T1–T16 en cada cambio |
| R-P3-2 | Se usa por error un rol con `bypassrls` en producción | Cadena de conexión con `app_runtime`; prueba al arrancar la aplicación que verifica que el rol actual no salta RLS (si lo salta, la aplicación no arranca) |
| R-P3-3 | Alguien configura el pooler en modo transacción y el contexto de empresa se cruza | Documentado en la lista de chequeo; prueba T8 |
| R-P3-4 | Restaurar una sola empresa es lento | Procedimiento probado antes de producción |
| R-P3-5 | Incumplimiento de la Ley 1581 al vender a terceros | Revisión legal antes del primer cliente externo |
| R-P3-6 | Robo o pérdida del equipo del POS | Solo catálogo y ventas pendientes en el equipo; desactivar la caja desde el sistema invalida su sincronización |

---

## 12. Bloque para `03-registro-decisiones.md`

```markdown
| ADR | Título | Estado | Paso |
|---|---|---|---|
| ADR-017 | Aislamiento por tablas compartidas: tenant_id NOT NULL + filtro global EF Core + RLS de PostgreSQL + FK compuestas con tenant_id; índices y únicos empiezan por tenant_id | Propuesta | P3 |
| ADR-018 | Empresa activa tomada solo de la sesión (claim tid); usuario global con membresías por empresa (roles y sucursales); nunca de URL/cuerpo/encabezado | Propuesta | P3 |
| ADR-019 | Conexión: rol app_runtime sin bypassrls; conexión directa o pooler en modo sesión (nunca transacción); app.tenant_id fijado al abrir cada conexión; Data API de Supabase desactivada | Propuesta | P3 |
| ADR-020 | Autorización RBAC con permisos modulo.recurso.accion, roles por empresa, alcance por sucursal; todo endpoint con política explícita | Propuesta | P3 |
| ADR-021 | Planes, suscripciones y módulos por empresa, verificados en backend; empresa suspendida en solo lectura y acepta ventas offline pendientes | Propuesta | P3 |
| ADR-022 | Administración de plataforma con rol PlatformAdmin + MFA; acceso a datos de una empresa solo por acceso de soporte temporal y auditado | Propuesta | P3 |
| ADR-023 | Sesiones y protección: cookie HttpOnly/Secure/SameSite=Lax, 12 h deslizante / 7 días absoluta, antiforgery, limitación de tasa, CSP y encabezados de seguridad | Propuesta | P3 |
| ADR-024 | Auditoría solo de inserción (sin UPDATE/DELETE para app_runtime) en entidades sensibles y eventos de seguridad | Propuesta | P3 |
| ADR-025 | Copias: Supabase diario + pg_dump semanal externo cifrado; RPO 24 h / RTO 4 h; restauración por empresa documentada; exportación por empresa | Propuesta | P3 |
| ADR-026 | Datos personales: región EE. UU. (país adecuado según SIC, Circular 005/2017); contrato de transmisión con cada empresa; revisión legal antes del primer cliente externo | Propuesta | P3 |
```

**Roles:** Administrador, General y Cajero (ver P4).
**Reglas confirmadas (P2):** RN-POS-001 sin stock no se vende; RN-POS-002 la caja se puede abrir sin internet.
**Decisiones pendientes:** roles definitivos del negocio; validación legal (Ley 1581); compatibilidad del pooler en modo sesión con el rol propio (P10.1).

---

## Fuentes

- Conexiones de Supabase (directa, pooler sesión/transacción, IPv4/IPv6): [Supabase Docs](https://supabase.com/docs/guides/database/connecting/connecting-to-postgres)
- Roles con `bypassrls` en Supabase: [Supabase Docs — Row Level Security](https://supabase.com/docs/guides/auth/row-level-security)
- Desactivar la Data API: [Supabase Docs — Hardening the Data API](https://cloud.snap.com/docs/guides/database/hardening-data-api)
- Precios Supabase (PITR, copias): [Supabase Pricing](https://supabase.com/pricing)
- Circular Externa 005 de 2017 (países adecuados, incluye EE. UU.): [Brigard Urrutia](https://www.bu.com.co/es/insights/noticias/circular-externa-005-del-10082017), [texto de la circular](https://normograma.icfes.gov.co/docs/pdf/circular_superindustria_0005_2017.pdf)
- Cláusulas contractuales modelo SIC (2026): [Asuntos Legales](https://www.asuntoslegales.com.co/analisis/sofia-navas-vera-4325984/nueva-circular-externa-instrucciones-sobre-las-clausulas-contractuales-modelo-para-la-transferencia-internacional-de-datos-personales-sic-4325987)
