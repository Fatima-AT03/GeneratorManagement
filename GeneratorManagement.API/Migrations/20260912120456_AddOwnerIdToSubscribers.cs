using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GeneratorManagement.API.Migrations
{
    public partial class AddOwnerIdToSubscribers : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "OwnerId",
                table: "Subscribers",
                type: "int",
                nullable: true);

            migrationBuilder.Sql(
                "UPDATE Subscribers SET OwnerId = (SELECT TOP 1 Id FROM Users WHERE RoleId = (SELECT Id FROM Roles WHERE Name = 'GeneratorOwner')) WHERE OwnerId IS NULL;");

            migrationBuilder.AlterColumn<int>(
                name: "OwnerId",
                table: "Subscribers",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Subscribers_OwnerId",
                table: "Subscribers",
                column: "OwnerId");

            migrationBuilder.AddForeignKey(
                name: "FK_Subscribers_Users_OwnerId",
                table: "Subscribers",
                column: "OwnerId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Subscribers_Users_OwnerId",
                table: "Subscribers");

            migrationBuilder.DropIndex(
                name: "IX_Subscribers_OwnerId",
                table: "Subscribers");

            migrationBuilder.DropColumn(
                name: "OwnerId",
                table: "Subscribers");
        }
    }
}
