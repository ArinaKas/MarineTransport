using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarineTransport.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddUserCrewMemberLink : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CrewMemberId",
                table: "Users",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_CrewMemberId",
                table: "Users",
                column: "CrewMemberId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Users_CrewMembers_CrewMemberId",
                table: "Users",
                column: "CrewMemberId",
                principalTable: "CrewMembers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Users_CrewMembers_CrewMemberId",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Users_CrewMemberId",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "CrewMemberId",
                table: "Users");
        }
    }
}
