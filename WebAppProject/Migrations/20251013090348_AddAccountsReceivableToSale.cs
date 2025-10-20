using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebAppProject.Migrations
{
    /// <inheritdoc />
    public partial class AddAccountsReceivableToSale : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AccountsReceivableId",
                table: "Sales",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Sales_AccountsReceivableId",
                table: "Sales",
                column: "AccountsReceivableId");

            migrationBuilder.AddForeignKey(
                name: "FK_Sales_AccountsReceivables_AccountsReceivableId",
                table: "Sales",
                column: "AccountsReceivableId",
                principalTable: "AccountsReceivables",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Sales_AccountsReceivables_AccountsReceivableId",
                table: "Sales");

            migrationBuilder.DropIndex(
                name: "IX_Sales_AccountsReceivableId",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "AccountsReceivableId",
                table: "Sales");
        }
    }
}
