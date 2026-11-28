using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaasEstetica.Infrastructure.Persistencia.Migrations
{
    /// <inheritdoc />
    public partial class Papeis : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte>(
                name: "Papel",
                table: "Usuarios",
                type: "tinyint",
                nullable: false,
                // Contas que já existem (só a de demonstração) viram Dono; 0 não é um papel válido.
                // O DEFAULT preenche as linhas existentes na própria criação da coluna: um UPDATE não as
                // alcançaria, porque a RLS esconde tudo de uma sessão sem tenant.
                defaultValue: (byte)1);

            // Sem DEFAULT depois disso: um insert que esquecesse o papel não pode virar Dono por acidente.
            migrationBuilder.AlterColumn<byte>(
                name: "Papel",
                table: "Usuarios",
                type: "tinyint",
                nullable: false,
                oldClrType: typeof(byte),
                oldType: "tinyint",
                oldDefaultValue: (byte)1);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Papel",
                table: "Usuarios");
        }
    }
}
