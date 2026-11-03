using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Ferreteria.Migrations.Migraciones
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "ten");

            migrationBuilder.EnsureSchema(
                name: "inv");

            migrationBuilder.CreateTable(
                name: "empresa",
                schema: "ten",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tipo_documento = table.Column<string>(type: "text", nullable: false),
                    numero_documento = table.Column<string>(type: "text", nullable: false),
                    digito_verificacion = table.Column<short>(type: "smallint", nullable: true),
                    razon_social = table.Column<string>(type: "text", nullable: false),
                    nombre_comercial = table.Column<string>(type: "text", nullable: false),
                    estado = table.Column<string>(type: "text", nullable: false),
                    zona_horaria = table.Column<string>(type: "text", nullable: false),
                    moneda = table.Column<string>(type: "character(3)", fixedLength: true, maxLength: 3, nullable: false),
                    creado_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_empresa", x => x.id);
                    table.CheckConstraint("ck_empresa_estado", "estado in ('prueba','activa','suspendida','cancelada')");
                    table.CheckConstraint("ck_empresa_tipo_documento", "tipo_documento in ('NIT','CC','CE')");
                });

            migrationBuilder.CreateTable(
                name: "unidad_medida",
                schema: "inv",
                columns: table => new
                {
                    codigo = table.Column<string>(type: "text", nullable: false),
                    nombre = table.Column<string>(type: "text", nullable: false),
                    permite_decimales = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_unidad_medida", x => x.codigo);
                });

            migrationBuilder.CreateTable(
                name: "sucursal",
                schema: "ten",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    codigo = table.Column<string>(type: "text", nullable: false),
                    nombre = table.Column<string>(type: "text", nullable: false),
                    direccion = table.Column<string>(type: "text", nullable: true),
                    ciudad = table.Column<string>(type: "text", nullable: true),
                    telefono = table.Column<string>(type: "text", nullable: true),
                    activa = table.Column<bool>(type: "boolean", nullable: false),
                    creado_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_sucursal", x => x.id);
                    table.UniqueConstraint("ak_sucursal_tenant_id_id", x => new { x.tenant_id, x.id });
                    table.ForeignKey(
                        name: "fk_sucursal_empresa_tenant_id",
                        column: x => x.tenant_id,
                        principalSchema: "ten",
                        principalTable: "empresa",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "bodega",
                schema: "ten",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sucursal_id = table.Column<Guid>(type: "uuid", nullable: false),
                    codigo = table.Column<string>(type: "text", nullable: false),
                    nombre = table.Column<string>(type: "text", nullable: false),
                    es_principal = table.Column<bool>(type: "boolean", nullable: false),
                    permite_venta = table.Column<bool>(type: "boolean", nullable: false),
                    activa = table.Column<bool>(type: "boolean", nullable: false),
                    creado_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bodega", x => x.id);
                    table.UniqueConstraint("ak_bodega_tenant_id_id", x => new { x.tenant_id, x.id });
                    table.ForeignKey(
                        name: "fk_bodega_empresa_tenant_id",
                        column: x => x.tenant_id,
                        principalSchema: "ten",
                        principalTable: "empresa",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_bodega_sucursal_tenant_id_sucursal_id",
                        columns: x => new { x.tenant_id, x.sucursal_id },
                        principalSchema: "ten",
                        principalTable: "sucursal",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "inv",
                table: "unidad_medida",
                columns: new[] { "codigo", "nombre", "permite_decimales" },
                values: new object[,]
                {
                    { "BULTO", "Bulto", false },
                    { "CJ", "Caja", false },
                    { "GL", "Galón", true },
                    { "KG", "Kilogramo", true },
                    { "LB", "Libra", true },
                    { "LT", "Litro", true },
                    { "MT", "Metro", true },
                    { "ROLLO", "Rollo", false },
                    { "UND", "Unidad", false }
                });

            migrationBuilder.CreateIndex(
                name: "ix_bodega_tenant_id_codigo",
                schema: "ten",
                table: "bodega",
                columns: new[] { "tenant_id", "codigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_bodega_tenant_id_sucursal_id",
                schema: "ten",
                table: "bodega",
                columns: new[] { "tenant_id", "sucursal_id" },
                unique: true,
                filter: "es_principal");

            migrationBuilder.CreateIndex(
                name: "ix_empresa_tipo_documento_numero_documento",
                schema: "ten",
                table: "empresa",
                columns: new[] { "tipo_documento", "numero_documento" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_sucursal_tenant_id_codigo",
                schema: "ten",
                table: "sucursal",
                columns: new[] { "tenant_id", "codigo" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "bodega",
                schema: "ten");

            migrationBuilder.DropTable(
                name: "unidad_medida",
                schema: "inv");

            migrationBuilder.DropTable(
                name: "sucursal",
                schema: "ten");

            migrationBuilder.DropTable(
                name: "empresa",
                schema: "ten");
        }
    }
}
