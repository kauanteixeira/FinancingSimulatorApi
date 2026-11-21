using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SimuladorFinanciamentoApi.Migrations
{
    /// <inheritdoc />
    public partial class AdicionaParametrosJsonEVersaoCalculo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ParametrosJson",
                table: "Simulacoes",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "VersaoCalculo",
                table: "Simulacoes",
                type: "integer",
                nullable: false,
                defaultValue: 1);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ParametrosJson",
                table: "Simulacoes");

            migrationBuilder.DropColumn(
                name: "VersaoCalculo",
                table: "Simulacoes");
        }
    }
}
