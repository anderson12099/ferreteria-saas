using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Ferreteria.Migrations.Migraciones
{
    /// <inheritdoc />
    public partial class Seguridad : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "seg");

            migrationBuilder.CreateTable(
                name: "permiso",
                schema: "seg",
                columns: table => new
                {
                    codigo = table.Column<string>(type: "text", nullable: false),
                    modulo_codigo = table.Column<string>(type: "text", nullable: false),
                    descripcion = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_permiso", x => x.codigo);
                });

            migrationBuilder.CreateTable(
                name: "rol",
                schema: "seg",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nombre = table.Column<string>(type: "text", nullable: false),
                    descripcion = table.Column<string>(type: "text", nullable: true),
                    es_sistema = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rol", x => x.id);
                    table.UniqueConstraint("ak_rol_tenant_id_id", x => new { x.tenant_id, x.id });
                });

            migrationBuilder.CreateTable(
                name: "usuario",
                schema: "seg",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    email = table.Column<string>(type: "text", nullable: false),
                    email_normalizado = table.Column<string>(type: "text", nullable: false),
                    nombre_completo = table.Column<string>(type: "text", nullable: false),
                    password_hash = table.Column<string>(type: "text", nullable: false),
                    sello_seguridad = table.Column<string>(type: "text", nullable: false),
                    dos_factores_habilitado = table.Column<bool>(type: "boolean", nullable: false),
                    bloqueado_hasta = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    intentos_fallidos = table.Column<int>(type: "integer", nullable: false),
                    es_platform_admin = table.Column<bool>(type: "boolean", nullable: false),
                    pin_autorizacion_hash = table.Column<string>(type: "text", nullable: true),
                    activo = table.Column<bool>(type: "boolean", nullable: false),
                    creado_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_usuario", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "rol_permiso",
                schema: "seg",
                columns: table => new
                {
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    rol_id = table.Column<Guid>(type: "uuid", nullable: false),
                    permiso_codigo = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rol_permiso", x => new { x.tenant_id, x.rol_id, x.permiso_codigo });
                    table.ForeignKey(
                        name: "fk_rol_permiso_permiso_permiso_codigo",
                        column: x => x.permiso_codigo,
                        principalSchema: "seg",
                        principalTable: "permiso",
                        principalColumn: "codigo",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_rol_permiso_rol_tenant_id_rol_id",
                        columns: x => new { x.tenant_id, x.rol_id },
                        principalSchema: "seg",
                        principalTable: "rol",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "membresia",
                schema: "seg",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    estado = table.Column<string>(type: "text", nullable: false),
                    todas_las_sucursales = table.Column<bool>(type: "boolean", nullable: false),
                    creado_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_membresia", x => x.id);
                    table.UniqueConstraint("ak_membresia_tenant_id_id", x => new { x.tenant_id, x.id });
                    table.CheckConstraint("ck_membresia_estado", "estado in ('activa','suspendida')");
                    table.ForeignKey(
                        name: "fk_membresia_usuario_usuario_id",
                        column: x => x.usuario_id,
                        principalSchema: "seg",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "membresia_rol",
                schema: "seg",
                columns: table => new
                {
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    membresia_id = table.Column<Guid>(type: "uuid", nullable: false),
                    rol_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_membresia_rol", x => new { x.tenant_id, x.membresia_id, x.rol_id });
                    table.ForeignKey(
                        name: "fk_membresia_rol_membresia_tenant_id_membresia_id",
                        columns: x => new { x.tenant_id, x.membresia_id },
                        principalSchema: "seg",
                        principalTable: "membresia",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_membresia_rol_rol_tenant_id_rol_id",
                        columns: x => new { x.tenant_id, x.rol_id },
                        principalSchema: "seg",
                        principalTable: "rol",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "seg",
                table: "permiso",
                columns: new[] { "codigo", "descripcion", "modulo_codigo" },
                values: new object[,]
                {
                    { "imp.importar", "Importar productos desde Excel", "IMP" },
                    { "inv.inventario.ajustar", "Ajustar inventario", "INV" },
                    { "inv.inventario.ver", "Consultar existencias y kárdex", "INV" },
                    { "inv.precios.gestionar", "Cambiar precios", "INV" },
                    { "inv.productos.gestionar", "Crear y editar productos", "INV" },
                    { "inv.productos.ver", "Consultar productos y precios", "INV" },
                    { "pos.caja.operar", "Abrir y cerrar caja", "POS" },
                    { "pos.descuentos.autorizar", "Autorizar descuentos", "POS" },
                    { "pos.devoluciones.registrar", "Registrar devoluciones", "POS" },
                    { "pos.vender", "Registrar ventas", "POS" },
                    { "pos.ventas.anular", "Anular ventas", "POS" },
                    { "pos.ventas.ver", "Consultar ventas", "POS" },
                    { "rep.reportes.ver", "Consultar reportes", "REP" },
                    { "seg.roles.gestionar", "Gestionar roles y permisos", "SEG" },
                    { "seg.usuarios.gestionar", "Crear, editar y desactivar usuarios", "SEG" },
                    { "seg.usuarios.ver", "Ver usuarios", "SEG" },
                    { "ten.empresa.configurar", "Configurar la empresa", "TEN" },
                    { "ten.sucursales.gestionar", "Crear y editar sucursales", "TEN" },
                    { "ten.sucursales.ver", "Ver sucursales", "TEN" }
                });

            migrationBuilder.CreateIndex(
                name: "ix_membresia_tenant_id_usuario_id",
                schema: "seg",
                table: "membresia",
                columns: new[] { "tenant_id", "usuario_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_membresia_usuario_id",
                schema: "seg",
                table: "membresia",
                column: "usuario_id");

            migrationBuilder.CreateIndex(
                name: "ix_membresia_rol_tenant_id_rol_id",
                schema: "seg",
                table: "membresia_rol",
                columns: new[] { "tenant_id", "rol_id" });

            migrationBuilder.CreateIndex(
                name: "ix_rol_tenant_id_nombre",
                schema: "seg",
                table: "rol",
                columns: new[] { "tenant_id", "nombre" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_rol_permiso_permiso_codigo",
                schema: "seg",
                table: "rol_permiso",
                column: "permiso_codigo");

            migrationBuilder.CreateIndex(
                name: "ix_usuario_email_normalizado",
                schema: "seg",
                table: "usuario",
                column: "email_normalizado",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "membresia_rol",
                schema: "seg");

            migrationBuilder.DropTable(
                name: "rol_permiso",
                schema: "seg");

            migrationBuilder.DropTable(
                name: "membresia",
                schema: "seg");

            migrationBuilder.DropTable(
                name: "permiso",
                schema: "seg");

            migrationBuilder.DropTable(
                name: "rol",
                schema: "seg");

            migrationBuilder.DropTable(
                name: "usuario",
                schema: "seg");
        }
    }
}
