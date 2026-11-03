# Cambios

## [0.1.0] — sin publicar
- P10.3: módulo SEG (usuarios, membresías, roles y permisos por empresa, plantillas Administrador/General/Cajero), sesión por cookie con empresa activa, bloqueo por intentos, antiforgery, límite de tasa, revalidación de sesión; errores con ProblemDetails y código, validación con FluentValidation, transacción por petición, logs Serilog con correlación; comando semilla; endpoint GET /api/ten/sucursales; pruebas de autenticación, permisos, T13 y T15.
- P10.2: AppDbContext único con esquema por módulo, filtro global por empresa, asignación automática de tenant_id, contexto RLS por transacción, entidades empresa/sucursal/bodega/unidad de medida, migrador con RLS y permisos automáticos, pruebas de aislamiento T1–T8 y T14 con Testcontainers.
- P10.1: estructura del monorepo, API .NET 10 con /api/salud, módulos vacíos del MVP, Angular 21 PWA con PrimeNG 21, PostgreSQL local en Docker, CI en GitHub Actions, prueba de impresión de 80 mm.
