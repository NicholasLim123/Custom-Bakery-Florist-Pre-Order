using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Custom_Bakery___Florist_Pre_Order.Migrations
{
    /// <inheritdoc />
    public partial class CompletePreOrderWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "Products",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "Products",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "DeliveryAddress",
                table: "PreOrders",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Notes",
                table: "PreOrders",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Phone",
                table: "PreOrders",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "SubmissionID",
                table: "PreOrders",
                type: "uniqueidentifier",
                nullable: false,
                defaultValueSql: "NEWID()");

            migrationBuilder.AddColumn<string>(
                name: "ProductName",
                table: "PreOrderItems",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "Quantity",
                table: "PreOrderItems",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<string>(
                name: "OptionName",
                table: "PreOrderItemOptions",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PasswordHash",
                table: "Admins",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "EmailLogs",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Recipient = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SentAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Success = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmailLogs", x => x.ID);
                });

            migrationBuilder.Sql("UPDATE i SET ProductName = p.ProductName FROM PreOrderItems i JOIN Products p ON i.ProductID = p.ProductID;");
            migrationBuilder.Sql("UPDATE i SET OptionName = p.OptionName FROM PreOrderItemOptions i JOIN ProductOptions p ON i.OptionID = p.OptionID;");

            migrationBuilder.CreateIndex(
                name: "IX_PreOrders_DeliveryDate_TimeSlotID_Status",
                table: "PreOrders",
                columns: new[] { "DeliveryDate", "TimeSlotID", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_PreOrders_SubmissionID",
                table: "PreOrders",
                column: "SubmissionID",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EmailLogs");

            migrationBuilder.DropIndex(
                name: "IX_PreOrders_DeliveryDate_TimeSlotID_Status",
                table: "PreOrders");

            migrationBuilder.DropIndex(
                name: "IX_PreOrders_SubmissionID",
                table: "PreOrders");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "DeliveryAddress",
                table: "PreOrders");

            migrationBuilder.DropColumn(
                name: "Notes",
                table: "PreOrders");

            migrationBuilder.DropColumn(
                name: "Phone",
                table: "PreOrders");

            migrationBuilder.DropColumn(
                name: "SubmissionID",
                table: "PreOrders");

            migrationBuilder.DropColumn(
                name: "ProductName",
                table: "PreOrderItems");

            migrationBuilder.DropColumn(
                name: "Quantity",
                table: "PreOrderItems");

            migrationBuilder.DropColumn(
                name: "OptionName",
                table: "PreOrderItemOptions");

            migrationBuilder.DropColumn(
                name: "PasswordHash",
                table: "Admins");
        }
    }
}
