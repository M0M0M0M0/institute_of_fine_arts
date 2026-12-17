using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InstituteOfFineArts.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class ExhibitionOffers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_entry_asking_price",
                table: "exhibition_entry");

            migrationBuilder.AddColumn<string>(
                name: "exhibition_offer",
                table: "submission",
                type: "varchar(10)",
                unicode: false,
                maxLength: 10,
                nullable: false,
                defaultValue: "NONE");

            migrationBuilder.AddColumn<decimal>(
                name: "offer_price",
                table: "submission",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "asking_price",
                table: "exhibition_entry",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AddCheckConstraint(
                name: "CK_submission_offer",
                table: "submission",
                sql: "[exhibition_offer] IN ('NONE','DISPLAY','SALE')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_submission_offer_price",
                table: "submission",
                sql: "([exhibition_offer] = 'SALE' AND [offer_price] > 0) OR ([exhibition_offer] <> 'SALE' AND [offer_price] IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_entry_asking_price",
                table: "exhibition_entry",
                sql: "[asking_price] IS NULL OR [asking_price] > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_entry_for_sale",
                table: "exhibition_entry",
                sql: "[status] NOT IN ('SOLD','UNSOLD') OR [asking_price] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_submission_offer",
                table: "submission");

            migrationBuilder.DropCheckConstraint(
                name: "CK_submission_offer_price",
                table: "submission");

            migrationBuilder.DropCheckConstraint(
                name: "CK_entry_asking_price",
                table: "exhibition_entry");

            migrationBuilder.DropCheckConstraint(
                name: "CK_entry_for_sale",
                table: "exhibition_entry");

            migrationBuilder.DropColumn(
                name: "exhibition_offer",
                table: "submission");

            migrationBuilder.DropColumn(
                name: "offer_price",
                table: "submission");

            migrationBuilder.AlterColumn<decimal>(
                name: "asking_price",
                table: "exhibition_entry",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldPrecision: 18,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_entry_asking_price",
                table: "exhibition_entry",
                sql: "[asking_price] > 0");
        }
    }
}
