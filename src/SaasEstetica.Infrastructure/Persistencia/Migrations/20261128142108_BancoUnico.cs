using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaasEstetica.Infrastructure.Persistencia.Migrations
{
    /// <inheritdoc />
    public partial class BancoUnico : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BancoDedicado",
                table: "Tenants");

            migrationBuilder.CreateIndex(
                name: "IX_TokensDeUsuario_TenantId",
                table: "TokensDeUsuario",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_LoginsDeUsuario_TenantId",
                table: "LoginsDeUsuario",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_ClaimsDeUsuario_TenantId",
                table: "ClaimsDeUsuario",
                column: "TenantId");

            migrationBuilder.AddForeignKey(
                name: "FK_ClaimsDeUsuario_Tenants_TenantId",
                table: "ClaimsDeUsuario",
                column: "TenantId",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LoginsDeUsuario_Tenants_TenantId",
                table: "LoginsDeUsuario",
                column: "TenantId",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_TokensDeUsuario_Tenants_TenantId",
                table: "TokensDeUsuario",
                column: "TenantId",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Usuarios_Tenants_TenantId",
                table: "Usuarios",
                column: "TenantId",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ClaimsDeUsuario_Tenants_TenantId",
                table: "ClaimsDeUsuario");

            migrationBuilder.DropForeignKey(
                name: "FK_LoginsDeUsuario_Tenants_TenantId",
                table: "LoginsDeUsuario");

            migrationBuilder.DropForeignKey(
                name: "FK_TokensDeUsuario_Tenants_TenantId",
                table: "TokensDeUsuario");

            migrationBuilder.DropForeignKey(
                name: "FK_Usuarios_Tenants_TenantId",
                table: "Usuarios");

            migrationBuilder.DropIndex(
                name: "IX_TokensDeUsuario_TenantId",
                table: "TokensDeUsuario");

            migrationBuilder.DropIndex(
                name: "IX_LoginsDeUsuario_TenantId",
                table: "LoginsDeUsuario");

            migrationBuilder.DropIndex(
                name: "IX_ClaimsDeUsuario_TenantId",
                table: "ClaimsDeUsuario");

            migrationBuilder.AddColumn<string>(
                name: "BancoDedicado",
                table: "Tenants",
                type: "varchar(100)",
                unicode: false,
                maxLength: 100,
                nullable: true);
        }
    }
}
