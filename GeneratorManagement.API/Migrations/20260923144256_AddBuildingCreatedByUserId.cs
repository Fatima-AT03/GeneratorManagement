using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GeneratorManagement.API.Migrations
{
    /// <inheritdoc />
    public partial class AddBuildingCreatedByUserId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CreatedByUserId",
                table: "Buildings",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Buildings_CreatedByUserId",
                table: "Buildings",
                column: "CreatedByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Buildings_Users_CreatedByUserId",
                table: "Buildings",
                column: "CreatedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Buildings_Users_CreatedByUserId",
                table: "Buildings");

            migrationBuilder.DropIndex(
                name: "IX_Buildings_CreatedByUserId",
                table: "Buildings");

            migrationBuilder.DropColumn(
                name: "CreatedByUserId",
                table: "Buildings");
        }
    }
}
