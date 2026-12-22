using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BitCart.Api.Migrations;

/// <inheritdoc />
public partial class _20261213142049_AddCartGuestTokenHash : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "GuestTokenHash",
            table: "Carts",
            type: "nvarchar(max)",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "GuestTokenHash",
            table: "Carts");
    }
}
