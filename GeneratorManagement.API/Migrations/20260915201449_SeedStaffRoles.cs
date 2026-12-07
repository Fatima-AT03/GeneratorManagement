using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GeneratorManagement.API.Migrations
{
    /// <inheritdoc />
    public partial class SeedStaffRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF NOT EXISTS (SELECT 1 FROM Roles WHERE Name = N'Technician')
                    INSERT INTO Roles (Name) VALUES (N'Technician');

                IF NOT EXISTS (SELECT 1 FROM Roles WHERE Name = N'Cashier')
                    INSERT INTO Roles (Name) VALUES (N'Cashier');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
