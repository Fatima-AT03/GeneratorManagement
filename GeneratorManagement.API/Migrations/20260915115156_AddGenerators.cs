using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GeneratorManagement.API.Migrations
{
    public partial class AddGenerators : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "AmpereAllocation",
                table: "Subscribers",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "GeneratorId",
                table: "Subscribers",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Generators",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    OwnerId = table.Column<int>(type: "int", nullable: false),
                    BuildingId = table.Column<int>(type: "int", nullable: true),
                    BrandModel = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ControllerModel = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CapacityKva = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    PhaseType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TotalAmpsAvailable = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Generators", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Generators_Buildings_BuildingId",
                        column: x => x.BuildingId,
                        principalTable: "Buildings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Generators_Users_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FuelLogs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GeneratorId = table.Column<int>(type: "int", nullable: false),
                    Date = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LitersAdded = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    Cost = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    RecordedByUserId = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FuelLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FuelLogs_Generators_GeneratorId",
                        column: x => x.GeneratorId,
                        principalTable: "Generators",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FuelLogs_Users_RecordedByUserId",
                        column: x => x.RecordedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReadingLogs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GeneratorId = table.Column<int>(type: "int", nullable: false),
                    Date = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RunHours = table.Column<decimal>(type: "decimal(10,1)", precision: 10, scale: 1, nullable: false),
                    OilStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TempC = table.Column<decimal>(type: "decimal(5,1)", precision: 5, scale: 1, nullable: true),
                    RecordedByUserId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReadingLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReadingLogs_Generators_GeneratorId",
                        column: x => x.GeneratorId,
                        principalTable: "Generators",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ReadingLogs_Users_RecordedByUserId",
                        column: x => x.RecordedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Subscribers_GeneratorId",
                table: "Subscribers",
                column: "GeneratorId");

            migrationBuilder.CreateIndex(
                name: "IX_FuelLogs_GeneratorId_Date",
                table: "FuelLogs",
                columns: new[] { "GeneratorId", "Date" });

            migrationBuilder.CreateIndex(
                name: "IX_FuelLogs_RecordedByUserId",
                table: "FuelLogs",
                column: "RecordedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Generators_BuildingId",
                table: "Generators",
                column: "BuildingId");

            migrationBuilder.CreateIndex(
                name: "IX_Generators_OwnerId",
                table: "Generators",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_ReadingLogs_GeneratorId_Date",
                table: "ReadingLogs",
                columns: new[] { "GeneratorId", "Date" });

            migrationBuilder.CreateIndex(
                name: "IX_ReadingLogs_RecordedByUserId",
                table: "ReadingLogs",
                column: "RecordedByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Subscribers_Generators_GeneratorId",
                table: "Subscribers",
                column: "GeneratorId",
                principalTable: "Generators",
                principalColumn: "Id");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Subscribers_Generators_GeneratorId",
                table: "Subscribers");

            migrationBuilder.DropTable(
                name: "FuelLogs");

            migrationBuilder.DropTable(
                name: "ReadingLogs");

            migrationBuilder.DropTable(
                name: "Generators");

            migrationBuilder.DropIndex(
                name: "IX_Subscribers_GeneratorId",
                table: "Subscribers");

            migrationBuilder.DropColumn(
                name: "AmpereAllocation",
                table: "Subscribers");

            migrationBuilder.DropColumn(
                name: "GeneratorId",
                table: "Subscribers");
        }
    }
}
