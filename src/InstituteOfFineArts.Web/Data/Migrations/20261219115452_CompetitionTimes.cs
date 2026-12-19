using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InstituteOfFineArts.Web.Data.Migrations
{
    /// <summary>
    /// The dates of a competition get a time. Existing rows keep their meaning: what begins starts at 00:00, the deadline and
    /// the end of grading last until 23:59:59 of their day.
    /// </summary>
    public partial class CompetitionTimes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // SQL Server cannot change a column that a check constraint uses
            migrationBuilder.DropCheckConstraint("CK_competition_dates", "competition");

            migrationBuilder.AlterColumn<DateTime>(
                name: "date",
                table: "competition_milestone",
                type: "datetime2(0)",
                precision: 0,
                nullable: false,
                oldClrType: typeof(DateOnly),
                oldType: "date");

            migrationBuilder.AlterColumn<DateTime>(
                name: "start_date",
                table: "competition",
                type: "datetime2(0)",
                precision: 0,
                nullable: false,
                oldClrType: typeof(DateOnly),
                oldType: "date");

            migrationBuilder.AlterColumn<DateTime>(
                name: "end_date",
                table: "competition",
                type: "datetime2(0)",
                precision: 0,
                nullable: false,
                oldClrType: typeof(DateOnly),
                oldType: "date");

            migrationBuilder.Sql("UPDATE [competition] SET [end_date] = DATEADD(second, 86399, [end_date]);");
            migrationBuilder.Sql("UPDATE [competition_milestone] SET [date] = DATEADD(second, 86399, [date]) WHERE [type] = 'GRADING_END';");

            migrationBuilder.AddCheckConstraint("CK_competition_dates", "competition", "[end_date] >= [start_date]");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint("CK_competition_dates", "competition");

            migrationBuilder.AlterColumn<DateOnly>(
                name: "date",
                table: "competition_milestone",
                type: "date",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2(0)",
                oldPrecision: 0);

            migrationBuilder.AlterColumn<DateOnly>(
                name: "start_date",
                table: "competition",
                type: "date",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2(0)",
                oldPrecision: 0);

            migrationBuilder.AlterColumn<DateOnly>(
                name: "end_date",
                table: "competition",
                type: "date",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2(0)",
                oldPrecision: 0);

            migrationBuilder.AddCheckConstraint("CK_competition_dates", "competition", "[end_date] >= [start_date]");
        }
    }
}
