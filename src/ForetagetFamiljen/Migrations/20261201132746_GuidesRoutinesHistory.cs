using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ForetagetFamiljen.Migrations
{
    /// <inheritdoc />
    public partial class GuidesRoutinesHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Guide_Intro",
                table: "Responsibilities",
                type: "TEXT",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Guide_Ownership",
                table: "Responsibilities",
                type: "TEXT",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Guide_Tasks",
                table: "Responsibilities",
                type: "TEXT",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Guide_Value",
                table: "Responsibilities",
                type: "TEXT",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Guide_Intro",
                table: "Areas",
                type: "TEXT",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Guide_Ownership",
                table: "Areas",
                type: "TEXT",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Guide_Tasks",
                table: "Areas",
                type: "TEXT",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Guide_Value",
                table: "Areas",
                type: "TEXT",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Completions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ResponsibilityId = table.Column<int>(type: "INTEGER", nullable: false),
                    TodoId = table.Column<int>(type: "INTEGER", nullable: true),
                    Title = table.Column<string>(type: "TEXT", nullable: false),
                    Due = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    DoneOn = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Who = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Completions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Completions_Responsibilities_ResponsibilityId",
                        column: x => x.ResponsibilityId,
                        principalTable: "Responsibilities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Completions_Todos_TodoId",
                        column: x => x.TodoId,
                        principalTable: "Todos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "People",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_People", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Routines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Time = table.Column<TimeOnly>(type: "TEXT", nullable: true),
                    WeekdaysOnly = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Routines", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RoutineSlots",
                columns: table => new
                {
                    RoutineId = table.Column<int>(type: "INTEGER", nullable: false),
                    Day = table.Column<int>(type: "INTEGER", nullable: false),
                    Who = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RoutineSlots", x => new { x.RoutineId, x.Day });
                    table.ForeignKey(
                        name: "FK_RoutineSlots_Routines_RoutineId",
                        column: x => x.RoutineId,
                        principalTable: "Routines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "People",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { "Parent1", "Förälder 1" },
                    { "Parent2", "Förälder 2" }
                });

            migrationBuilder.InsertData(
                table: "Routines",
                columns: new[] { "Id", "Name", "Time", "WeekdaysOnly" },
                values: new object[,]
                {
                    { 1, "Lämning på förskolan", new TimeOnly(8, 0, 0), true },
                    { 2, "Hämtning på förskolan", new TimeOnly(16, 0, 0), true },
                    { 3, "Middag", new TimeOnly(17, 30, 0), false },
                    { 4, "Nattning", new TimeOnly(19, 0, 0), false }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Completions_ResponsibilityId",
                table: "Completions",
                column: "ResponsibilityId");

            migrationBuilder.CreateIndex(
                name: "IX_Completions_TodoId",
                table: "Completions",
                column: "TodoId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Completions");

            migrationBuilder.DropTable(
                name: "People");

            migrationBuilder.DropTable(
                name: "RoutineSlots");

            migrationBuilder.DropTable(
                name: "Routines");

            migrationBuilder.DropColumn(
                name: "Guide_Intro",
                table: "Responsibilities");

            migrationBuilder.DropColumn(
                name: "Guide_Ownership",
                table: "Responsibilities");

            migrationBuilder.DropColumn(
                name: "Guide_Tasks",
                table: "Responsibilities");

            migrationBuilder.DropColumn(
                name: "Guide_Value",
                table: "Responsibilities");

            migrationBuilder.DropColumn(
                name: "Guide_Intro",
                table: "Areas");

            migrationBuilder.DropColumn(
                name: "Guide_Ownership",
                table: "Areas");

            migrationBuilder.DropColumn(
                name: "Guide_Tasks",
                table: "Areas");

            migrationBuilder.DropColumn(
                name: "Guide_Value",
                table: "Areas");
        }
    }
}
