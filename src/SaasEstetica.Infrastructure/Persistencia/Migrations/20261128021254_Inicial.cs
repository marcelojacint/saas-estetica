using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaasEstetica.Infrastructure.Persistencia.Migrations
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(ScriptSql.Ler("seguranca/schema.sql"));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF SCHEMA_ID(N'seguranca') IS NOT NULL DROP SCHEMA seguranca;");
        }
    }
}
