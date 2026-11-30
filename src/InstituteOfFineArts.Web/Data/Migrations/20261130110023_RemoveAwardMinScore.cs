using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InstituteOfFineArts.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class RemoveAwardMinScore : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_competition_award_min_score",
                table: "competition_award");

            migrationBuilder.DropColumn(
                name: "min_score",
                table: "competition_award");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "min_score",
                table: "competition_award",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_competition_award_min_score",
                table: "competition_award",
                sql: "[min_score] IS NULL OR ([min_score] >= 0 AND [min_score] <= 100)");
        }
    }
}
