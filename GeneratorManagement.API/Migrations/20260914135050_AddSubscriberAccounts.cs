using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GeneratorManagement.API.Migrations
{
   
    public partial class AddSubscriberAccounts : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SubscriberAccounts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Phone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsActivated = table.Column<bool>(type: "bit", nullable: false),
                    ActivationCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ActivationCodeExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ActivationFailedAttempts = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubscriberAccounts", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SubscriberAccounts_Phone",
                table: "SubscriberAccounts",
                column: "Phone",
                unique: true);

            migrationBuilder.Sql(@"
INSERT INTO SubscriberAccounts
    (Phone, PasswordHash, IsActivated, ActivationCode, ActivationCodeExpiresAt, ActivationFailedAttempts, CreatedAt)
SELECT Phone, PasswordHash, IsActivated, ActivationCode, ActivationCodeExpiresAt, ActivationFailedAttempts, CreatedAt
FROM (
    SELECT
        CAST(Phone AS nvarchar(20)) AS Phone,
        PasswordHash, IsActivated, ActivationCode, ActivationCodeExpiresAt, ActivationFailedAttempts, CreatedAt,
        ROW_NUMBER() OVER (PARTITION BY CAST(Phone AS nvarchar(20)) ORDER BY IsActivated DESC, Id) AS RowNum
    FROM Subscribers
) s
WHERE s.RowNum = 1;");

            migrationBuilder.AddColumn<int>(
                name: "AccountId",
                table: "Subscribers",
                type: "int",
                nullable: true);

            migrationBuilder.Sql(@"
UPDATE s
SET s.AccountId = a.Id
FROM Subscribers s
JOIN SubscriberAccounts a ON a.Phone = CAST(s.Phone AS nvarchar(20));");

            migrationBuilder.AlterColumn<int>(
                name: "AccountId",
                table: "Subscribers",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Subscribers_AccountId",
                table: "Subscribers",
                column: "AccountId");

            migrationBuilder.AddForeignKey(
                name: "FK_Subscribers_SubscriberAccounts_AccountId",
                table: "Subscribers",
                column: "AccountId",
                principalTable: "SubscriberAccounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.DropColumn(name: "ActivationCode", table: "Subscribers");
            migrationBuilder.DropColumn(name: "ActivationCodeExpiresAt", table: "Subscribers");
            migrationBuilder.DropColumn(name: "ActivationFailedAttempts", table: "Subscribers");
            migrationBuilder.DropColumn(name: "IsActivated", table: "Subscribers");
            migrationBuilder.DropColumn(name: "PasswordHash", table: "Subscribers");
            migrationBuilder.DropColumn(name: "Phone", table: "Subscribers");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Phone",
                table: "Subscribers",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PasswordHash",
                table: "Subscribers",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsActivated",
                table: "Subscribers",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "ActivationCode",
                table: "Subscribers",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ActivationCodeExpiresAt",
                table: "Subscribers",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ActivationFailedAttempts",
                table: "Subscribers",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql(@"
UPDATE s
SET s.Phone = a.Phone,
    s.PasswordHash = a.PasswordHash,
    s.IsActivated = a.IsActivated,
    s.ActivationCode = a.ActivationCode,
    s.ActivationCodeExpiresAt = a.ActivationCodeExpiresAt,
    s.ActivationFailedAttempts = a.ActivationFailedAttempts
FROM Subscribers s
JOIN SubscriberAccounts a ON a.Id = s.AccountId;");

            migrationBuilder.DropForeignKey(
                name: "FK_Subscribers_SubscriberAccounts_AccountId",
                table: "Subscribers");

            migrationBuilder.DropIndex(
                name: "IX_Subscribers_AccountId",
                table: "Subscribers");

            migrationBuilder.DropColumn(
                name: "AccountId",
                table: "Subscribers");

            migrationBuilder.DropTable(
                name: "SubscriberAccounts");
        }
    }
}
