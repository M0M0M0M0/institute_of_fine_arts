using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InstituteOfFineArts.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class MilestoneTypes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "type",
                table: "competition_milestone",
                type: "varchar(20)",
                unicode: false,
                maxLength: 20,
                nullable: false,
                defaultValue: "OTHER");

            migrationBuilder.CreateIndex(
                name: "UX_competition_milestone_type",
                table: "competition_milestone",
                columns: new[] { "competition_id", "type" },
                unique: true,
                filter: "[type] <> 'OTHER'");

            migrationBuilder.AddCheckConstraint(
                name: "CK_competition_milestone_type",
                table: "competition_milestone",
                sql: "[type] IN ('OTHER','ANNOUNCED','GRADING_START','GRADING_END','RESULTS')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_competition_milestone_type",
                table: "competition_milestone");

            migrationBuilder.DropCheckConstraint(
                name: "CK_competition_milestone_type",
                table: "competition_milestone");

            migrationBuilder.DropColumn(
                name: "type",
                table: "competition_milestone");
        }
    }
}
