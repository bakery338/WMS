
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WMS.DataAccess.Migrations
{
    public partial class AddInventoryMovementOperationKey : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // START NEW MODIFICATION
            // Add nullable column first
            migrationBuilder.AddColumn<string>(
                name: "OperationKey",
                table: "InventoryMovements",
                type: "nvarchar(36)",
                maxLength: 36,
                nullable: true);

            // Generate a unique GUID for existing records
            migrationBuilder.Sql(
                @"UPDATE InventoryMovements
                  SET OperationKey = CONVERT(nvarchar(36), NEWID())
                  WHERE OperationKey IS NULL;");

            // Make the column required
            migrationBuilder.AlterColumn<string>(
                name: "OperationKey",
                table: "InventoryMovements",
                type: "nvarchar(36)",
                maxLength: 36,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(36)",
                oldMaxLength: 36,
                oldNullable: true);

            // Create unique index
            migrationBuilder.CreateIndex(
                name: "IX_InventoryMovements_OperationKey",
                table: "InventoryMovements",
                column: "OperationKey",
                unique: true);
            // END NEW MODIFICATION
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_InventoryMovements_OperationKey",
                table: "InventoryMovements");

            migrationBuilder.DropColumn(
                name: "OperationKey",
                table: "InventoryMovements");
        }
    }
}
