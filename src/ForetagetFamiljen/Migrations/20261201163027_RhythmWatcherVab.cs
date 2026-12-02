using ForetagetFamiljen.Data;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForetagetFamiljen.Migrations
{
    /// <inheritdoc />
    public partial class RhythmWatcherVab : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Rhythm",
                table: "Responsibilities",
                type: "TEXT",
                nullable: false,
                defaultValue: "Weekly");

            migrationBuilder.AddColumn<string>(
                name: "Watcher",
                table: "Responsibilities",
                type: "TEXT",
                nullable: false,
                defaultValue: "Unassigned");

            migrationBuilder.AddColumn<bool>(
                name: "Vab",
                table: "Events",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            // From here on: data, so a database that is already in use ends up like a new one. Rows are found by their
            // seeded name, so whatever the family renamed or deleted is left alone, and running it again changes nothing.
            // A new database has no rows yet at this point; Seed fills it afterwards.

            // Rhythm from the same list Seed uses. Renamed and own responsibilities keep the column default, Weekly.
            foreach (var g in Seed.Areas().SelectMany(a => a.Responsibilities).GroupBy(r => r.Rhythm))
                migrationBuilder.Sql($"UPDATE Responsibilities SET Rhythm = '{g.Key}' WHERE Name IN ({string.Join(", ", g.Select(r => Q(r.Name)))});");

            // The owner is the first contact: one more task line, same text as in Data/Guide.
            // Skipped where the tasks are empty, already say it, or would pass the 2000 characters the form allows.
            void AddTask(string name, string line) => migrationBuilder.Sql($"""
                UPDATE Responsibilities SET Guide_Tasks = Guide_Tasks || char(10) || {Q(line)}
                WHERE Name = {Q(name)} AND trim(Guide_Tasks) <> '' AND Guide_Tasks NOT LIKE '%första kontakt%'
                  AND length(Guide_Tasks) < {2000 - line.Length};
                """);
            AddTask("Läsa information från förskolan", "Stå som första kontakt hos förskolan, så att de ringer och skriver till dig först");
            AddTask("Vårdbesök", "Stå som första kontakt hos vårdcentralen och BVC");
            AddTask("Tandläkare", "Stå som första kontakt hos tandvården, så att kallelserna kommer till dig");

            // The owner also does the groundwork: one more sentence on what owning it means, on the same terms (limit 1000).
            void AddOwnership(string table, string name, string sentence) => migrationBuilder.Sql($"""
                UPDATE {table} SET Guide_Ownership = Guide_Ownership || ' ' || {Q(sentence)}
                WHERE Name = {Q(name)} AND trim(Guide_Ownership) <> '' AND Guide_Ownership NOT LIKE '%Förarbetet ingår%'
                  AND length(Guide_Ownership) < {1000 - sentence.Length};
                """);
            AddOwnership("Areas", "Tillfälliga projekt", "Förarbetet ingår i ansvaret: du tar reda på alternativen och lägger fram ett förslag, så att din partner kan ta ställning utan att göra om jobbet.");
            AddOwnership("Responsibilities", "Större inköp", "Förarbetet ingår i ansvaret: du lägger också fram ett förslag, så att din partner kan ta ställning utan att göra om jobbet.");

            // Hemberedskap is new in the seed list: added to Hemmet with its guide from Data/Guide/06.json,
            // unless that area is gone or a responsibility with the name already exists.
            var h = Seed.Guides().SelectMany(a => a.Responsibilities ?? []).FirstOrDefault(r => r.Name == "Hemberedskap")?.ToGuide();
            if (h != null) migrationBuilder.Sql($"""
                INSERT INTO Responsibilities (AreaId, Name, Owner, Rhythm, Watcher, Guide_Intro, Guide_Tasks, Guide_Value, Guide_Ownership)
                SELECT Id, 'Hemberedskap', 'Unassigned', 'Sometimes', 'Unassigned', {Q(h.Intro)}, {Q(h.Tasks)}, {Q(h.Value)}, {Q(h.Ownership)}
                FROM Areas WHERE Name = 'Hemmet' AND NOT EXISTS (SELECT 1 FROM Responsibilities WHERE Name = 'Hemberedskap')
                ORDER BY Id LIMIT 1;
                """);
        }

        static string Q(string s) => "'" + s.Replace("'", "''") + "'";

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Rhythm",
                table: "Responsibilities");

            migrationBuilder.DropColumn(
                name: "Watcher",
                table: "Responsibilities");

            migrationBuilder.DropColumn(
                name: "Vab",
                table: "Events");
        }
    }
}
