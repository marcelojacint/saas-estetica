using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaasEstetica.Infrastructure.Persistencia.Migrations
{
    /// <inheritdoc />
    public partial class RowLevelSecurity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(ScriptSql.Ler("seguranca/fn_PredicadoTenant.sql"));
            migrationBuilder.Sql(ScriptSql.Ler("seguranca/sp_AtualizarPoliticaTenant.sql"));
            migrationBuilder.Sql("EXEC seguranca.sp_AtualizarPoliticaTenant;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM sys.security_policies WHERE name = N'PoliticaTenant' AND schema_id = SCHEMA_ID(N'seguranca'))
                    DROP SECURITY POLICY seguranca.PoliticaTenant;
                DROP PROCEDURE IF EXISTS seguranca.sp_AtualizarPoliticaTenant;
                DROP FUNCTION IF EXISTS seguranca.fn_PredicadoTenant;
                """);
        }
    }
}
