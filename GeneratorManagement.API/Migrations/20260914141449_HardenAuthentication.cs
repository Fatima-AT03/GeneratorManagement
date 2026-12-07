using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GeneratorManagement.API.Migrations
{
    public partial class HardenAuthentication : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "ActivationCode",
                table: "SubscriberAccounts",
                newName: "ActivationCodeHash");

            migrationBuilder.Sql(
                "UPDATE SubscriberAccounts SET ActivationCodeHash = NULL, ActivationCodeExpiresAt = NULL;");

            migrationBuilder.AddColumn<int>(
                name: "FailedLoginAttempts",
                table: "Users",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "LockoutEndsAt",
                table: "Users",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "MustChangePassword",
                table: "Users",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "TokenVersion",
                table: "Users",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "ActivationLockedUntil",
                table: "SubscriberAccounts",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FailedLoginAttempts",
                table: "SubscriberAccounts",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "LockoutEndsAt",
                table: "SubscriberAccounts",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TokenVersion",
                table: "SubscriberAccounts",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FailedLoginAttempts",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "LockoutEndsAt",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "MustChangePassword",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "TokenVersion",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "ActivationLockedUntil",
                table: "SubscriberAccounts");

            migrationBuilder.DropColumn(
                name: "FailedLoginAttempts",
                table: "SubscriberAccounts");

            migrationBuilder.DropColumn(
                name: "LockoutEndsAt",
                table: "SubscriberAccounts");

            migrationBuilder.DropColumn(
                name: "TokenVersion",
                table: "SubscriberAccounts");

            migrationBuilder.RenameColumn(
                name: "ActivationCodeHash",
                table: "SubscriberAccounts",
                newName: "ActivationCode");
        }
    }
}
