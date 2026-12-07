using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RMSWebApi.Migrations
{
    /// <inheritdoc />
    public partial class AddLastUsedTotpStep : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "LastUsedTotpStep",
                table: "UsersR",
                type: "bigint",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastUsedTotpStep",
                table: "UsersR");
        }
    }
}
