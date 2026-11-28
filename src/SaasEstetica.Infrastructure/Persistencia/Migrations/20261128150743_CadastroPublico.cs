using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaasEstetica.Infrastructure.Persistencia.Migrations
{
    /// <inheritdoc />
    public partial class CadastroPublico : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ConfirmacaoDeEmailEnviadaEm",
                table: "Usuarios",
                type: "datetimeoffset",
                nullable: true);

            // Contas que já existem (a de demonstração e as de quem já testou) ficam com o nome vazio. O DEFAULT
            // preenche as linhas na criação da coluna: um UPDATE não as alcançaria, por causa da RLS.
            migrationBuilder.AddColumn<string>(
                name: "Nome",
                table: "Usuarios",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            // Sem DEFAULT depois disso: conta nova sem nome é erro de programação, não um nome vazio.
            migrationBuilder.AlterColumn<string>(
                name: "Nome",
                table: "Usuarios",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldDefaultValue: "");

            migrationBuilder.CreateTable(
                name: "AceitesDeDocumentos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Documento = table.Column<byte>(type: "tinyint", nullable: false),
                    Versao = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    AceitoEm = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CriadoEm = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    AtualizadoEm = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AceitesDeDocumentos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AceitesDeDocumentos_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AceitesDeDocumentos_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Assinaturas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Situacao = table.Column<byte>(type: "tinyint", nullable: false),
                    TesteComecaEm = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    TesteTerminaEm = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CriadoEm = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    AtualizadoEm = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Assinaturas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Assinaturas_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AceitesDeDocumentos_TenantId_UsuarioId_Documento_Versao",
                table: "AceitesDeDocumentos",
                columns: new[] { "TenantId", "UsuarioId", "Documento", "Versao" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AceitesDeDocumentos_UsuarioId",
                table: "AceitesDeDocumentos",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Assinaturas_TenantId",
                table: "Assinaturas",
                column: "TenantId",
                unique: true);

            // Tabelas novas com TenantId entram na política de Row-Level Security (database/README.md).
            migrationBuilder.Sql("EXEC seguranca.sp_AtualizarPoliticaTenant;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // A política referencia as tabelas com SCHEMABINDING: sai antes delas e volta para as que sobrarem.
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM sys.security_policies WHERE name = N'PoliticaTenant' AND schema_id = SCHEMA_ID(N'seguranca'))
                    DROP SECURITY POLICY seguranca.PoliticaTenant;
                """);

            migrationBuilder.DropTable(
                name: "AceitesDeDocumentos");

            migrationBuilder.DropTable(
                name: "Assinaturas");

            migrationBuilder.DropColumn(
                name: "ConfirmacaoDeEmailEnviadaEm",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "Nome",
                table: "Usuarios");

            migrationBuilder.Sql("EXEC seguranca.sp_AtualizarPoliticaTenant;");
        }
    }
}
