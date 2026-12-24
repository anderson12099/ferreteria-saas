using System;
using System.Net;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Ferreteria.Migrations.Migraciones
{
    /// <inheritdoc />
    public partial class ConfiguracionMarca : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "cfg");

            migrationBuilder.CreateTable(
                name: "auditoria",
                schema: "seg",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: true),
                    ocurrido_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    accion = table.Column<string>(type: "text", nullable: false),
                    entidad = table.Column<string>(type: "text", nullable: false),
                    entidad_id = table.Column<Guid>(type: "uuid", nullable: true),
                    antes = table.Column<string>(type: "jsonb", nullable: true),
                    despues = table.Column<string>(type: "jsonb", nullable: true),
                    ip = table.Column<IPAddress>(type: "inet", nullable: true),
                    correlacion_id = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_auditoria", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "marca_empresa",
                schema: "cfg",
                columns: table => new
                {
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    logo_ruta = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    color_primario = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: true),
                    color_secundario = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: true),
                    actualizado_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_marca_empresa", x => x.tenant_id);
                    table.ForeignKey(
                        name: "fk_marca_empresa_empresa_tenant_id",
                        column: x => x.tenant_id,
                        principalSchema: "ten",
                        principalTable: "empresa",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "seg",
                table: "permiso",
                columns: new[] { "codigo", "descripcion", "modulo_codigo" },
                values: new object[,]
                {
                    { "cfg.marca.gestionar", "Cambiar el logotipo y colores de la empresa", "CFG" },
                    { "cfg.marca.ver", "Consultar la marca de la empresa", "CFG" }
                });

            migrationBuilder.Sql("""
                insert into seg.rol_permiso (tenant_id, rol_id, permiso_codigo)
                select r.tenant_id, r.id, p.codigo
                from seg.rol r
                join seg.permiso p on
                    (r.nombre = 'Administrador' and p.codigo in ('cfg.marca.ver', 'cfg.marca.gestionar'))
                    or (r.nombre in ('General', 'Cajero') and p.codigo = 'cfg.marca.ver')
                on conflict (tenant_id, rol_id, permiso_codigo) do nothing;
                """);

            migrationBuilder.CreateIndex(
                name: "ix_auditoria_tenant_id_ocurrido_en",
                schema: "seg",
                table: "auditoria",
                columns: new[] { "tenant_id", "ocurrido_en" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                delete from seg.rol_permiso
                where permiso_codigo in ('cfg.marca.ver', 'cfg.marca.gestionar');
                """);

            migrationBuilder.DropTable(
                name: "auditoria",
                schema: "seg");

            migrationBuilder.DropTable(
                name: "marca_empresa",
                schema: "cfg");

            migrationBuilder.DeleteData(
                schema: "seg",
                table: "permiso",
                keyColumn: "codigo",
                keyValue: "cfg.marca.gestionar");

            migrationBuilder.DeleteData(
                schema: "seg",
                table: "permiso",
                keyColumn: "codigo",
                keyValue: "cfg.marca.ver");
        }
    }
}
