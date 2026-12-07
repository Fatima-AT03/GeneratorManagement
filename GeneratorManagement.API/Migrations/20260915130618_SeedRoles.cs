using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GeneratorManagement.API.Migrations
{
    /// <inheritdoc />
    public partial class SeedRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Roles",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.CreateIndex(
                name: "IX_Roles_Name",
                table: "Roles",
                column: "Name",
                unique: true);

            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM Roles WHERE Id = 1 AND Name <> N'Admin')
                    THROW 50000, 'Role Id 1 exists but is not Admin. Fix the Roles table, then run this migration again.', 1;

                IF EXISTS (SELECT 1 FROM Roles WHERE Id = 2 AND Name <> N'GeneratorOwner')
                    THROW 50000, 'Role Id 2 exists but is not GeneratorOwner. Fix the Roles table, then run this migration again.', 1;

                SET IDENTITY_INSERT Roles ON;

                IF NOT EXISTS (SELECT 1 FROM Roles WHERE Id = 1)
                    INSERT INTO Roles (Id, Name) VALUES (1, N'Admin');

                IF NOT EXISTS (SELECT 1 FROM Roles WHERE Id = 2)
                    INSERT INTO Roles (Id, Name) VALUES (2, N'GeneratorOwner');

                SET IDENTITY_INSERT Roles OFF;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Roles_Name",
                table: "Roles");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Roles",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);
        }
    }
}
