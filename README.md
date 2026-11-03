# Ferretería SaaS

Plataforma SaaS multiempresa para ferreterías (ERP + POS). Diseño aprobado en `docs/` (P1–P9; decisiones en `docs/03-registro-decisiones.md`).

## Requisitos

- .NET 10 SDK · Node 22 · Docker Desktop · Git

## Ejecutar en local (≈ 10 minutos)

```powershell
# 1. Base de datos local (PostgreSQL en Docker)
copy .env.example .env
docker compose up -d

# 2. API .NET (http://localhost:5080)
dotnet restore Ferreteria.sln
dotnet run --project src/Ferreteria.Api

# 3. Frontend Angular (http://localhost:4200), en otra terminal
cd web/ferreteria-app
npm install
npm start
```

Abrir http://localhost:4200: la pantalla de inicio muestra el estado de `/api/salud`.
Resultado esperado: **Estado ok · Base de datos ok · Rol sin bypass de RLS: sí**.

## Base de datos: migraciones y aislamiento (P10.2)

Una sola vez por equipo: `dotnet tool install --global dotnet-ef`

```powershell
# Crear la migración inicial (solo la primera vez; queda en src/Ferreteria.Migrations/Migraciones y se sube a Git)
dotnet ef migrations add Inicial --project src/Ferreteria.Migrations --output-dir Migraciones

# Aplicar migraciones + RLS + permisos del rol app_runtime en la base local de Docker
dotnet run --project src/Ferreteria.Migrations
```

Cada vez que cambie el modelo: `dotnet ef migrations add <Nombre> --project src/Ferreteria.Migrations --output-dir Migraciones`
y luego `dotnet run --project src/Ferreteria.Migrations`. El migrador usa el rol propietario; la API usa siempre `app_runtime`.

## Primera empresa y usuario administrador (P10.3)

```powershell
dotnet run --project src/Ferreteria.Migrations -- semilla --empresa "Ferretería 20 de Julio" --nit 900123456 --dv 7 --correo tu-correo@ejemplo.com --nombre "Tu Nombre" --clave "una-clave-de-10-o-mas"
```

Crea la empresa con su sucursal principal y bodega, los roles Administrador, General y Cajero, y tu usuario Administrador.
Endpoints de sesión: `POST /api/auth/ingresar`, `POST /api/auth/empresa`, `GET /api/auth/sesion`, `POST /api/auth/salir`, `GET /api/auth/csrf`.
Toda petición que modifica datos (salvo el ingreso) exige el encabezado `X-XSRF-TOKEN` con el valor de la cookie `XSRF-TOKEN`.

## Pruebas

```powershell
dotnet test Ferreteria.sln          # incluye las pruebas de aislamiento: requieren Docker Desktop abierto
cd web/ferreteria-app; npx ng test --watch=false
```

## Estructura

| Carpeta | Contenido |
|---|---|
| `src/Ferreteria.Api` | Host de la API: composición, middleware, endpoints transversales |
| `src/Ferreteria.SharedKernel` | Contexto de empresa, tipos comunes y `AppDbContext` (ADR-013) |
| `src/Ferreteria.Migrations` | Migraciones EF Core + migrador (aplica RLS y permisos) |
| `src/Modules/*` | Módulos del MVP: Tenancy (TEN), Seguridad (SEG), Inventario (INV), Importacion (IMP), Pos (POS), Reportes (REP) |
| `tests/` | Pruebas de arquitectura, de la API y de aislamiento entre empresas (PostgreSQL real con Testcontainers) |
| `web/ferreteria-app` | Angular 21 PWA (PrimeNG 21) |
| `tools/db/init` | Script inicial de la base local (rol `app_runtime` sin BYPASSRLS) |
| `docs/` | Documentos de diseño P1–P9 y registro de decisiones |

## Prueba de impresión (RG-08)

Con la impresora térmica como predeterminada, abrir Chrome así y pulsar "Imprimir recibo de prueba":

```powershell
& "C:\Program Files\Google\Chrome\Application\chrome.exe" --kiosk-printing --app=http://localhost:4200/poc/impresion
```

Si imprime sin mostrar el diálogo y el ancho de 80 mm es correcto, la prueba de concepto queda aprobada.

## Convenciones

Commits con Conventional Commits en español (`feat(pos): …`), ramas cortas y pull request con CI verde (ADR-051, ADR-052).
