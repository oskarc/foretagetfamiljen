using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForetagetFamiljen.Migrations
{
    /// <inheritdoc />
    public partial class WeekPlans : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "WeekPlans",
                columns: table => new
                {
                    Monday = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Meals = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    Shopper = table.Column<string>(type: "TEXT", nullable: false),
                    Weekend = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeekPlans", x => x.Monday);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WeekPlans");
        }
    }
}
