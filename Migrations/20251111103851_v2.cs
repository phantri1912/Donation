using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Donation.Migrations
{
    /// <inheritdoc />
    public partial class v2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "UserID",
                table: "Project",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_Project_User",
                table: "Project",
                column: "UserID");

            migrationBuilder.AddForeignKey(
                name: "FK_Project_UserAccount",
                table: "Project",
                column: "UserID",
                principalTable: "UserAccount",
                principalColumn: "UserID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Project_UserAccount",
                table: "Project");

            migrationBuilder.DropIndex(
                name: "IX_Project_User",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "UserID",
                table: "Project");
        }
    }
}
