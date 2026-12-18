using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarineTransport.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddCargoOperationWeight : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "TotalWeightTons",
                table: "CargoOperations",
                type: "TEXT",
                precision: 18,
                scale: 3,
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TotalWeightTons",
                table: "CargoOperations");
        }
    }
}
