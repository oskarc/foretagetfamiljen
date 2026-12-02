using ForetagetFamiljen.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ForetagetFamiljen.Tests;

public class FoundationTests
{
    // An in-memory database lives as long as its connection is open; the context closes it when disposed.
    static FamilyDb NewDb()
    {
        var db = new FamilyDb(new DbContextOptionsBuilder<FamilyDb>().UseSqlite("Data Source=:memory:").Options);
        db.Database.OpenConnection();
        return db;
    }

    [Fact]
    public void Seed_list_gives_every_responsibility_a_rhythm()
    {
        var all = Seed.Areas().SelectMany(a => a.Responsibilities).ToList();
        Assert.Equal(Rhythm.Daily, all.Single(r => r.Name == "Matlagning").Rhythm);
        Assert.Equal(Rhythm.Weekly, all.Single(r => r.Name == "Tvätt").Rhythm);
        Assert.Equal(Rhythm.Sometimes, all.Single(r => r.Name == "Hemberedskap").Rhythm);
        Assert.Equal("Hemberedskap", Seed.Areas().Single(a => a.Name == "Hemmet").Responsibilities[^1].Name);
        Assert.Equal(5, all.Count(r => r.Rhythm == Rhythm.Daily));
        Assert.Equal(24, all.Count(r => r.Rhythm == Rhythm.Weekly));
        Assert.Equal(60, all.Count(r => r.Rhythm == Rhythm.Sometimes));
    }

    [Fact]
    public async Task Owner_counts_by_rhythm_counts_each_owners_responsibilities_per_rhythm()
    {
        using var db = NewDb();
        db.Database.Migrate();
        db.Areas.Add(new Area
        {
            Name = "Test",
            Responsibilities =
            [
                new() { Name = "a", Owner = Owner.Parent1, Rhythm = Rhythm.Daily },
                new() { Name = "b", Owner = Owner.Parent1, Rhythm = Rhythm.Daily },
                new() { Name = "c", Owner = Owner.Parent1, Rhythm = Rhythm.Sometimes },
                new() { Name = "d", Owner = Owner.Parent2 }, // one the user adds: Weekly
                new() { Name = "e", Owner = Owner.Both, Rhythm = Rhythm.Daily },
            ],
        });
        db.SaveChanges();

        var counts = await db.OwnerCountsByRhythmAsync();
        Assert.Equal(2, counts[Rhythm.Daily][Owner.Parent1]);
        Assert.Equal(1, counts[Rhythm.Daily][Owner.Both]);
        Assert.Equal(1, counts[Rhythm.Weekly][Owner.Parent2]);
        Assert.Equal(1, counts[Rhythm.Sometimes][Owner.Parent1]);
        Assert.Equal(4, counts.Values.Sum(owners => owners.Count)); // nothing else, so nobody unassigned
    }

    // The family's database: made by the previous version, edited by them, then opened by this version.
    [Fact]
    public void Upgrade_gives_a_database_in_use_what_a_new_one_gets_and_keeps_the_familys_text()
    {
        var guides = Seed.Guides();
        Seed.GuideText Guide(string name) => guides.SelectMany(a => a.Responsibilities!.Append(a)).Single(g => g.Name == name);
        // What the previous version seeded: today's text without the added line or sentence.
        string TasksBefore(string name) => string.Join('\n', Guide(name).Tasks[..^1]);
        string OwnershipBefore(string name) => Guide(name).Ownership.Split(" Förarbetet ingår")[0];
        string[] firstContact = ["Läsa information från förskolan", "Vårdbesök", "Tandläkare"];

        using var db = NewDb();
        var migrator = db.GetService<IMigrator>();
        migrator.Migrate("GuidesRoutinesHistory");
        db.Database.ExecuteSql($"""
            INSERT INTO Areas (Id, Name, SortOrder, Guide_Ownership) VALUES
                (1, 'Hemmet', 0, NULL), (2, 'Tillfälliga projekt', 1, {OwnershipBefore("Tillfälliga projekt")}), (3, 'Barnen', 2, NULL);
            INSERT INTO Responsibilities (Id, AreaId, Name, Owner, Guide_Tasks, Guide_Ownership) VALUES
                (1, 1, 'Tvätt', 'Parent1', NULL, NULL),
                (2, 1, 'Matlagning', 'Parent2', NULL, NULL),
                (3, 1, 'Putsa fönster med farmor', 'Both', 'Ringa farmor', 'Vår egen text'),
                (4, 2, 'Större inköp', 'Unassigned', NULL, {OwnershipBefore("Större inköp")}),
                (5, 3, {firstContact[0]}, 'Parent1', {TasksBefore(firstContact[0])}, NULL),
                (6, 3, {firstContact[1]}, 'Parent1', {TasksBefore(firstContact[1])}, NULL),
                (7, 3, {firstContact[2]}, 'Parent1', {TasksBefore(firstContact[2])}, NULL),
                (8, 3, 'Vårdbesök', 'Parent2', 'Vi står redan som första kontakt hos BVC', NULL),
                (9, 3, 'Tandläkare', 'Parent2', NULL, NULL);
            """);

        migrator.Migrate();
        Check();
        // Down and up again: the data step now runs on its own result and must not add anything twice.
        migrator.Migrate("GuidesRoutinesHistory");
        migrator.Migrate();
        Check();

        void Check()
        {
            var r = db.Responsibilities.AsNoTracking().ToDictionary(r => r.Id);
            Assert.Equal(10, r.Count);

            var h = Assert.Single(r.Values, x => x.Name == "Hemberedskap");
            Assert.Equal((1, Owner.Unassigned, Rhythm.Sometimes, Owner.Unassigned), (h.AreaId, h.Owner, h.Rhythm, h.Watcher));
            var hg = Guide("Hemberedskap").ToGuide();
            Assert.Equal((hg.Intro, hg.Tasks, hg.Value, hg.Ownership), (h.Guide.Intro, h.Guide.Tasks, h.Guide.Value, h.Guide.Ownership));

            // Rhythm by name; a name the seed list does not know gets the default.
            Assert.Equal(Rhythm.Weekly, r[1].Rhythm);
            Assert.Equal(Rhythm.Daily, r[2].Rhythm);
            Assert.Equal(Rhythm.Weekly, r[3].Rhythm);
            Assert.Equal(Rhythm.Sometimes, r[4].Rhythm);

            // The added line and sentence are there once, and the text is word for word what a new database gets.
            for (var i = 0; i < 3; i++)
                Assert.Equal(string.Join('\n', Guide(firstContact[i]).Tasks), r[5 + i].Guide.Tasks);
            Assert.Equal(Guide("Större inköp").Ownership, r[4].Guide.Ownership);
            Assert.Equal(Guide("Tillfälliga projekt").Ownership, db.Areas.AsNoTracking().Single(a => a.Id == 2).Guide.Ownership);

            // Left alone: tasks that already say it, empty tasks, and the family's own row and owners.
            Assert.Equal("Vi står redan som första kontakt hos BVC", r[8].Guide.Tasks);
            Assert.Null(r[9].Guide.Tasks);
            Assert.Equal((Owner.Both, "Ringa farmor", "Vår egen text"), (r[3].Owner, r[3].Guide.Tasks, r[3].Guide.Ownership));
            Assert.Equal(Owner.Parent1, r[1].Owner);
            Assert.Null(db.Areas.AsNoTracking().Single(a => a.Id == 1).Guide.Ownership);
        }
    }
}
