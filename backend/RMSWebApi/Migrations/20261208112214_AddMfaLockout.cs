using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RMSWebApi.Migrations
{
    /// <inheritdoc />
    public partial class AddMfaLockout : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "FailedMfaAttempts",
                table: "UsersR",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "MfaLockedUntil",
                table: "UsersR",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FailedMfaAttempts",
                table: "UsersR");

            migrationBuilder.DropColumn(
                name: "MfaLockedUntil",
                table: "UsersR");
        }
    }
}
