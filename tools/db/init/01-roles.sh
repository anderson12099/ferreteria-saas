#!/bin/bash
# Se ejecuta una sola vez, al crear el volumen de PostgreSQL local (docker compose).
# Crea el rol de la aplicación SIN superusuario ni BYPASSRLS (ADR-019) y la extensión de búsqueda (P4).
set -euo pipefail

psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname "$POSTGRES_DB" <<-EOSQL
  CREATE ROLE app_runtime LOGIN PASSWORD '${APP_RUNTIME_PASSWORD}'
    NOSUPERUSER NOBYPASSRLS NOCREATEDB NOCREATEROLE;
  GRANT CONNECT ON DATABASE "${POSTGRES_DB}" TO app_runtime;
  CREATE EXTENSION IF NOT EXISTS pg_trgm;
EOSQL
