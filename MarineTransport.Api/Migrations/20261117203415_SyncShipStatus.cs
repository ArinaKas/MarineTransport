using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarineTransport.Api.Migrations
{
    /// <inheritdoc />
    public partial class SyncShipStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ShipStatus",
                table: "Ships",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ShipStatus",
                table: "Ships");
        }
    }
}
