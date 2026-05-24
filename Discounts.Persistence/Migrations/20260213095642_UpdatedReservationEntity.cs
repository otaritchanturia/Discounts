using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Discounts.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UpdatedReservationEntity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "PurchaseTotal",
                table: "Reservations",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PurchaseTotal",
                table: "Reservations");
        }
    }
}
