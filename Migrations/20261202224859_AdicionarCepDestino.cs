using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Logistica_API.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarCepDestino : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "cep_destino",
                table: "entregas",
                type: "character varying(8)",
                maxLength: 8,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "cep_destino",
                table: "entregas");
        }
    }
}
