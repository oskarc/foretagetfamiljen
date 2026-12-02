using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForetagetFamiljen.Migrations
{
    /// <inheritdoc />
    public partial class YearlyEvents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "RepeatYearly",
                table: "Events",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RepeatYearly",
                table: "Events");
        }
    }
}
