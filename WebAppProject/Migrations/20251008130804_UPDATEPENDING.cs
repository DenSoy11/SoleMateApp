using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebAppProject.Migrations
{
    /// <inheritdoc />
    public partial class UPDATEPENDING : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SaleId",
                table: "Transactions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PayMongoReference",
                table: "PendingOrders",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_SaleId",
                table: "Transactions",
                column: "SaleId");

            migrationBuilder.AddForeignKey(
                name: "FK_Transactions_Sales_SaleId",
                table: "Transactions",
                column: "SaleId",
                principalTable: "Sales",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Transactions_Sales_SaleId",
                table: "Transactions");

            migrationBuilder.DropIndex(
                name: "IX_Transactions_SaleId",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "SaleId",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "PayMongoReference",
                table: "PendingOrders");
        }
    }
}
