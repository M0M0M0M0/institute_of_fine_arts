using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InstituteOfFineArts.Web.Data.Migrations
{
    /// <summary>
    /// BR-29: a competition can stop publishing its results by itself at the results milestone (column auto_publish);
    /// every existing competition keeps doing it.
    /// </summary>
    public partial class AutoPublishResults : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "auto_publish",
                table: "competition",
                type: "bit",
                nullable: false,
                defaultValue: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "auto_publish",
                table: "competition");
        }
    }
}
