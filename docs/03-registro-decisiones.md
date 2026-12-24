| ADR-064 | CFG es dueño de la marca visual por empresa (logotipo y colores semánticos); TEN conserva la identidad legal y preferencias operativas. La marca usa `ten.empresa.nombre_comercial` como nombre visible; el Administrador puede cambiarla y los miembros autenticados pueden verla. Configuración separada por tenant, RLS y almacenamiento privado de logotipos. No incluye aprobaciones de inventario ni roles configurables | Aprobada (2026-12-04) | P11 |
# Registro de decisiones (actualizar al cerrar cada paso)

> Copia aquí los ADRs aprobados. Claude debe tratar esto como verdad vigente.
> Detalle de cada decisión: `DIAGNOSTICO_TECNICO_INICIAL.md`, `P1_STACK_TECNOLOGICO.md`, `P2_ARQUITECTURA_Y_PATRONES.md`, `P3_MULTIEMPRESA_Y_SEGURIDAD.md`, `P4_MODELO_DATOS_NUCLEO.md`, `P5_MODELO_DATOS_COMERCIAL.md`, `P6_PRODUCCION_Y_CENTROS_DE_COSTOS.md`, `P7_FRONTEND_Y_ESTRUCTURA.md`, `P8_INFRAESTRUCTURA_PRUEBAS_RIESGOS.md`, `P9_ARQUITECTURA_CONSOLIDADA.md`.

## Decisiones aprobadas
| ADR | Título | Estado | Paso |
|---|---|---|---|
| ADR-000 | Mockup Figma Make solo como referencia de UX; el producto se construye desde cero (sin reutilizar código, modelo de datos ni diseño visual) | Aprobada (2026-11-02) | Diagnóstico |
| ADR-001 | POS con offline de caja acotado (ventas de contado), preparado para ampliarse | Aprobada (2026-11-02) | P0 |
| ADR-002 | Backend .NET 10 LTS (ASP.NET Core) | Aprobada (2026-11-02) | P0 |
| ADR-003 | Alcance reducido del MVP: base multiempresa, productos/inventario, importación Excel, POS contado, caja, reportes básicos | Aprobada (2026-11-02) | P0 |
| ADR-004 | Frontend **Angular 21** PWA + **PrimeNG 21** (decisión del propietario 2026-11-02: se prefiere la 21, en soporte LTS, sobre la 22); IndexedDB (Dexie) para el POS offline; sin app nativa | Aprobada (2026-11-02, revisada en P10.1) | P1/P10 |
| ADR-005 | Base de datos PostgreSQL | Aprobada (2026-11-02) | P1 |
| ADR-006 | **Revisada (P8):** solo Vercel + Supabase. Demo: Vercel Hobby + Supabase Free. Producción: Vercel Pro (Angular + .NET en contenedor en Vercel Functions, región iad1) + Supabase Pro (East US). Supabase solo como BD y Storage vía backend; Data API desactivada; sin Supabase Auth. Azure eliminado | Aprobada (2026-11-02, revisada en P8) | P1/P8 |
| ADR-007 | Autenticación con ASP.NET Core Identity y cookie HttpOnly en el mismo dominio | Aprobada (2026-11-02) | P1 |
| ADR-008 | **Revisada (P8):** sin broker ni Redis; outbox en PostgreSQL procesado al final de cada petición + barrido cada minuto con Supabase Cron llamando a un endpoint protegido; Excel procesado por partes; conciliación diaria con Vercel Cron; caché en memoria por instancia | Aprobada (2026-11-02, revisada en P8) | P1/P8 |
| ADR-009 | **Revisada (P8):** errores y rendimiento con Sentry (backend y frontend); logs de Vercel (retención corta); alertas de negocio desde la BD; pruebas xUnit/Testcontainers, Vitest, Playwright | Aprobada (2026-11-02, revisada en P8) | P1/P8 |
| ADR-010 | Monolito modular en .NET; microservicios descartados | Aprobada (2026-11-02) | P2 |
| ADR-011 | Módulos MVP: TEN, SEG, INV, IMP, POS (incluye caja y medios de pago), REP; dependencias en un solo sentido verificadas con pruebas de arquitectura | Aprobada (2026-11-02) | P2 |
| ADR-012 | Un proyecto por módulo, internal por defecto; vertical slices; dominio rico solo en ventas, inventario y caja; sin capas Clean/hexagonal | Aprobada (2026-11-02) | P2 |
| ADR-013 | Un solo AppDbContext con esquema PostgreSQL por módulo (validar con prueba de concepto en P10.1) | Aprobada (2026-11-02) | P2 |
| ADR-014 | Comunicación entre módulos: contratos síncronos en la misma transacción; outbox para efectos posteriores; REP lee vistas SQL | Aprobada (2026-11-02) | P2 |
| ADR-015 | Sincronización offline por lotes, idempotente, versionada, una transacción por venta, precio cobrado respetado | Aprobada (2026-11-02) | P2 |
| ADR-016 | Patrones: usar DI, Strategy, Adapter (externos), Outbox, DTO, Result, CQRS ligero, State ligero, métodos de fábrica; NO Repository genérico, UoW propio, Specification, MediatR | Aprobada (2026-11-02) | P2 |
| ADR-017 | Aislamiento por tablas compartidas: tenant_id NOT NULL + filtro global EF Core + RLS de PostgreSQL + FK compuestas con tenant_id; índices y únicos empiezan por tenant_id | Aprobada (2026-11-02) | P3 |
| ADR-018 | Empresa activa tomada solo de la sesión (claim tid); usuario global con membresías por empresa (roles y sucursales) | Aprobada (2026-11-02) | P3 |
| ADR-019 | **Revisada (P8):** rol app_runtime sin bypassrls; pooler de Supabase en modo transacción; cada petición en una transacción explícita con set_config('app.tenant_id', tid, true) (local a la transacción); sin sentencias preparadas del lado del servidor; Data API desactivada | Aprobada (2026-11-02, revisada en P8) | P3/P8 |
| ADR-020 | Autorización RBAC con permisos modulo.recurso.accion, roles por empresa, alcance por sucursal; todo endpoint con política explícita | Aprobada (2026-11-02) | P3 |
| ADR-021 | Planes, suscripciones y módulos por empresa verificados en backend; empresa suspendida en solo lectura y acepta ventas offline pendientes | Aprobada (2026-11-02) | P3 |
| ADR-022 | Administración de plataforma con rol PlatformAdmin + MFA; acceso a datos de una empresa solo por acceso de soporte temporal y auditado | Aprobada (2026-11-02) | P3 |
| ADR-023 | Sesiones y protección: cookie HttpOnly/Secure/SameSite=Lax, 12 h deslizante / 7 días absoluta, antiforgery, limitación de tasa, CSP y encabezados | Aprobada (2026-11-02) | P3 |
| ADR-024 | Auditoría solo de inserción en entidades sensibles y eventos de seguridad | Aprobada (2026-11-02) | P3 |
| ADR-025 | Copias: Supabase diario + pg_dump semanal externo cifrado; RPO 24 h / RTO 4 h; restauración y exportación por empresa | Aprobada (2026-11-02) | P3 |
| ADR-026 | Datos personales: región EE. UU.; contrato de transmisión con cada empresa; revisión legal antes del primer cliente externo | Aprobada (2026-11-02) | P3 |
| ADR-027 | Producto = unidad vendible (SKU); variantes como productos que comparten un grupo opcional con atributos jsonb | Aprobada (2026-11-02) | P4 |
| ADR-028 | Precio base en el producto + precio opcional por sucursal (inv.precio_sucursal); con IVA incluido; tarifa de IVA por producto | Aprobada (2026-11-02) | P4 |
| ADR-029 | Código de barras por producto (admite varios), con factor opcional; único por empresa. Venta por medida o peso con cantidades decimales | Aprobada (2026-11-02) | P4 |
| ADR-030 | Inventario: saldo por bodega + kárdex inmutable con cantidad con signo; un documento no genera dos movimientos; conciliación nocturna | Aprobada (2026-11-02) | P4 |
| ADR-031 | Costo promedio ponderado por producto y empresa | Aprobada (2026-11-02) | P4 |
| ADR-032 | Roles y permisos propios por empresa; usuario global; plantillas Administrador, General, Cajero (Bodeguero eliminado) | Aprobada (2026-11-02) | P4 |
| ADR-033 | Convenciones de datos: snake_case en español, UUID v7, tenant_id primera columna, FK compuestas, timestamptz UTC, xmin, estados con CHECK, borrado lógico | Aprobada (2026-11-02) | P4 |
| ADR-034 | Migraciones EF Core con SQL propio para RLS/permisos/vistas; aplicadas antes del despliegue con rol propietario; expandir y contraer | Aprobada (2026-11-02) | P4 |
| ADR-035 | Una bodega por sucursal, creada automáticamente; sin traslados entre bodegas en el MVP | Aprobada (2026-11-02) | P4 |
| ADR-036 | P5 detallado solo para el MVP (ventas, pagos, caja); clientes, compras, facturación y cotizaciones esbozados con puntos de conexión | Aprobada (2026-11-02) | P5 |
| ADR-037 | Venta con copia de descripción, precio cobrado, IVA y costo por línea; anulación como estado + movimiento de devolución de inventario | Aprobada (2026-11-02) | P5 |
| ADR-038 | Pagos múltiples por venta; medios de pago por empresa con tipo fijo; siembra Efectivo y Daviplata; solo efectivo entra al arqueo | Aprobada (2026-11-02) | P5 |
| ADR-039 | Caja registrada a un equipo con prefijo y consecutivo; el servidor asigna el número inicial en cada registro | Aprobada (2026-11-02) | P5 |
| ADR-040 | Sesión de caja con id del equipo (apertura offline), una abierta por caja, sin retiros durante el día, arqueo por medio de pago, cierre en línea con 0 pendientes | Aprobada (2026-11-02) | P5 |
| ADR-041 | IVA por línea desde precio con IVA incluido, totales en pesos enteros; recibo "Documento no válido como factura" | Aprobada (2026-11-02) | P5 |
| ADR-042 | Descuentos solo del Administrador al finalizar la venta, prorrateados por línea; autorización con PIN (seg.usuario.pin_autorizacion_hash), válida offline con hash lento y bloqueo | Aprobada (2026-11-02) | P5 |
| ADR-043 | Anulación completa solo con la sesión abierta; sesiones cerradas → devolución total en la sesión actual, en línea, solo Administrador; sin devoluciones parciales | Aprobada (2026-11-02) | P5 |
| ADR-044 | P6 como esbozo: PRD y CCS se detallan al iniciar la fase 4; cambios sobre entidades aprobadas solo aditivos | Aprobada (2026-11-02) | P6 |
| ADR-045 | Producción: fórmula versionada + orden con consumo esperado vs real; costo unitario = (MP real + MO + indirectos) / cantidad; lotes solo si se justifica | Aprobada (2026-11-02) | P6 |
| ADR-046 | Centros de costos genéricos por tipo; ingresos y costos etiquetados por centro; servicios y alquileres como ventas de productos tipo servicio | Aprobada (2026-11-02) | P6 |
| ADR-047 | Frontend por módulo de negocio, standalone y zoneless, estado con signals, sin NgRx | Aprobada (2026-11-02) | P7 |
| ADR-048 | Cliente TypeScript generado desde OpenAPI; interceptores de credenciales, XSRF, correlación y errores | Aprobada (2026-11-02) | P7 |
| ADR-049 | Sistema visual nuevo con tokens sobre PrimeNG; POS táctil y operable por teclado; accesibilidad AA | Aprobada (2026-11-02) | P7 |
| ADR-050 | Monorepo GitHub (src, web, tests, docs, tools) | Aprobada (2026-11-02) | P7 |
| ADR-051 | Dominio en español, términos técnicos en inglés; Conventional Commits; formato en CI | Aprobada (2026-11-02) | P7 |
| ADR-052 | Trunk-based, main protegida, PR con CI; demo automática; producción con etiqueta manual; SemVer único | Aprobada (2026-11-02) | P7 |
| ADR-053 | Ambientes Local (Docker), Demo (sin datos reales) y Producción | Aprobada (2026-11-02) | P7 |
| ADR-054 | Región: Vercel Functions en iad1 (Washington D.C.) y Supabase en East US (North Virginia) | Aprobada (2026-11-02) | P8 |
| ADR-055 | Demo USD 0 (Vercel Hobby + Supabase Free, datos ficticios); producción ~USD 45 (Vercel Pro + Supabase Pro); al operar con ventas reales se exige Vercel Pro (Hobby es no comercial) | Aprobada (2026-11-02) | P8 |
| ADR-056 | Pipeline: CI bloqueante en PR (incluye T1–T16); demo automática desde main; producción por etiqueta con migraciones antes del código; reversión por redespliegue, BD solo hacia adelante | Aprobada (2026-11-02) | P8 |
| ADR-057 | Copia externa semanal cifrada (pg_dump + Storage) vía GitHub Actions a Cloudflare R2; clave privada fuera de GitHub; simulacro trimestral | Aprobada (2026-11-02) | P8 |
| ADR-058 | Correo transaccional con Resend (capa gratuita) | Aprobada (2026-11-02) | P8 |
| ADR-059 | Monitoreo: Sentry + alertas técnicas y de negocio (pendientes de sincronizar, outbox, ventas sin stock, conciliación, copias, disco) | Aprobada (2026-11-02) | P8 |
| ADR-060 | Pruebas por niveles con casos de cálculo compartidos C#/TS, E2E críticos (incluido offline), pruebas de riesgo y carga con k6 antes del primer cliente externo; cobertura ≥ 80 % en dominio | Aprobada (2026-11-02) | P8 |
| ADR-061 | Construcción local primero: API con dotnet run, PostgreSQL local en Docker (postgres:17, rol app_runtime sin BYPASSRLS creado por script) y Angular con ng serve; las pruebas de concepto de nube (.NET en Vercel, Supabase Cron, pooler) se hacen antes del primer despliegue | Aprobada (2026-11-02) | P10.1 |
| ADR-062 | Capa de datos multiempresa (P10.2): AppDbContext con filtro global por empresa; tenant_id asignado por interceptor (se ignora el del cliente, no se puede cambiar); set_config local al iniciar cada transacción y AutoTransactionBehavior=Always; comandos con empresa fuera de transacción lanzan error; migrador que aplica RLS forzado + política a toda tabla con tenant_id, DML solo en tablas de negocio, solo lectura en catálogos y plataforma, y cada empresa solo lee su fila en ten.empresa | Aprobada (2026-11-02, implementación de ADR-013/017/019) | P10.2 |
| ADR-063 | Autenticación (P10.3): cookie HttpOnly con empresa activa (tid) y membresía (mid); contraseñas con PasswordHasher de ASP.NET Core Identity, sin UserManager; bloqueo tras 5 intentos por 15 min; revalidación de sesión cada 5 min y vencimiento absoluto de 7 días; permisos por política "permiso:{codigo}" con caché de 60 s por empresa; antiforgery por encabezado X-XSRF-TOKEN (exento el ingreso); membresías al iniciar sesión vía función SECURITY DEFINER seg.membresias_de_usuario; altas de empresa con el rol propietario (comando semilla) | Aprobada (2026-11-02) | P10.3 |

## Supuestos vigentes
- Riesgo fiscal RG-05 (el MVP no emite documentos electrónicos DIAN) **asumido por el propietario** sin consulta previa al contador (2026-11-02). El cálculo y redondeo de IVA queda como Supuesto.
- Roles iniciales por empresa (Confirmado 2026-11-02): Administrador (dueño del sistema en la ferretería), General (solo vende y consulta), Cajero. Rol Bodeguero eliminado.
- Precios con IVA incluido; pueden variar levemente por sucursal y se definen en la carga de productos (Confirmado).
- Venta por unidad, por caja y por medida o peso (tornillos, cemento, cable) con valor por unidad de medida; cada producto tiene su código de barras (Confirmado).
- Una bodega por sucursal (Confirmado).
- País: Colombia (Confirmado); facturación electrónica fuera del MVP (Confirmado).
- 1 a 2 cajas simultáneas por sucursal.
- "Algo moderno" = punto de venta web/tablet, no software POS tradicional.
- Escala: año 1, 1–5 empresas; año 3, hasta 50; 1–3 sucursales y <15 usuarios por empresa.
- Hardware: lector USB, impresora térmica 80 mm, cajón conectado a la impresora.
- Presupuesto nube: < USD 100/mes (producción estimada ~USD 45). Comercialización: plan mensual por empresa + módulos + cargo por sucursal.

## Decisiones pendientes
- Rol de base de datos para escrituras de plataforma (alta de empresas, planes, suscripciones): app_runtime ya no puede escribirlas (P10.3)
- Verificar en Supabase si el rol propietario tiene BYPASSRLS antes de usar HasData en tablas con tenant_id (antes del primer despliegue)
- Producción de pintura: fabricación por lotes, mezcla a la medida o ambas (fase 4)
- Estrategia de aislamiento multi-tenant (P3)
- Método de impresión de recibos (prueba con hardware real)
- Situación fiscal de la ferretería (consultar con contador)
- A validar en P10.1: .NET en Vercel Functions (uno o dos proyectos Vercel), Supabase Cron + pg_net llamando al endpoint de outbox, pooler en modo transacción con el rol propio, pg_trgm disponible, EF Core con entidades internal multiensamblado
- Validación legal Ley 1581 antes del primer cliente externo

## Requerimientos confirmados (RF/RN/RNF)
- RN-POS-001: No se puede vender un producto sin stock suficiente. En línea lo bloquea el servidor; sin internet lo bloquea la caja con su copia local. Si dos cajas offline venden la última unidad, la venta se registra y se genera alerta "venta sin stock" (Confirmado 2026-11-02).
- RN-SEG-002: Solo el Administrador carga productos (manual o Excel), cambia precios y modifica inventario. El rol General no toca inventario ni faltantes, no carga productos, no elimina ni administra (Confirmado 2026-11-02).
- RN-POS-002: La caja se puede abrir sin internet; el cierre exige conexión (apertura Confirmada; cierre con conexión Propuesta).
- RN-POS-003: Los descuentos solo los autoriza el Administrador, al finalizar la venta; incluidos en el MVP (Confirmado 2026-11-02).
- RN-POS-004: Solo se anula la venta completa (sin devoluciones parciales en el MVP) y no sin límite de fecha; las ventas de días anteriores se manejan de otra forma (propuesta: devolución total en la sesión actual) (Confirmado / mecanismo Propuesta).
- RN-POS-005: Medios de pago del MVP: efectivo y Daviplata; sin datáfono (Confirmado 2026-11-02). Reemplaza "efectivo, transferencia, tarjeta" de 01-contexto-producto.md.
- RN-POS-006: No hay retiros de efectivo durante el día; el efectivo se retira al cierre (Confirmado 2026-11-02).
- Datos del cliente en ventas de contado: no en el MVP (Confirmado 2026-11-02).
