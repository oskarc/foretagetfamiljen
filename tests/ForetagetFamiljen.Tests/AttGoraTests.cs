using ForetagetFamiljen.Data;
using ForetagetFamiljen.Pages;
using Microsoft.EntityFrameworkCore;

namespace ForetagetFamiljen.Tests;

public class AttGoraTests
{
    // An in-memory database lives as long as its connection is open; the context closes it when disposed.
    static FamilyDb NewDb()
    {
        var db = new FamilyDb(new DbContextOptionsBuilder<FamilyDb>().UseSqlite("Data Source=:memory:").Options);
        db.Database.OpenConnection();
        db.Database.Migrate();
        return db;
    }

    [Fact]
    public void Each_timeframe_ends_on_its_day_and_unknown_falls_back_to_this_week()
    {
        var tue = new DateOnly(2026, 12, 1);
        Assert.Equal(tue, AttGoraModel.EndOf("idag", tue));
        Assert.Equal(new DateOnly(2026, 12, 6), AttGoraModel.EndOf("vecka", tue)); // the Sunday
        Assert.Equal(new DateOnly(2026, 12, 6), AttGoraModel.EndOf("vecka", new(2026, 12, 6)));
        Assert.Equal(new DateOnly(2026, 12, 15), AttGoraModel.EndOf("14", tue));
        Assert.Equal(new DateOnly(2026, 12, 31), AttGoraModel.EndOf("30", tue));
        Assert.Null(AttGoraModel.EndOf("allt", tue));
        Assert.Equal(AttGoraModel.EndOf("vecka", tue), AttGoraModel.EndOf(null, tue));
        Assert.Equal(AttGoraModel.EndOf("vecka", tue), AttGoraModel.EndOf("bråk", tue));
    }

    static async Task<FamilyDb> SeededAsync()
    {
        var today = Schedule.Today;
        var db = NewDb();
        db.Areas.Add(new Area
        {
            Name = "Test",
            Responsibilities =
            [
                new() { Name = "A", Owner = Owner.Parent1, Todos = [
                    new() { Title = "sen", Due = today.AddDays(-3) },
                    new() { Title = "om fem dagar", Due = today.AddDays(5) },
                    new() { Title = "om tjugo dagar", Due = today.AddDays(20) },
                    new() { Title = "utan datum" },
                    new() { Title = "klar", Due = today, Done = true }] },
                new() { Name = "B", Owner = Owner.Parent2, Todos = [new() { Title = "idag", Due = today }] },
                new() { Name = "C", Owner = Owner.Unassigned, Todos = [new() { Title = "ingen ägare", Due = today }] },
            ],
        });
        await db.SaveChangesAsync();
        return db;
    }

    static async Task<Dictionary<Owner, string[]>> ListAsync(FamilyDb db, string? tid)
    {
        var m = new AttGoraModel(db);
        await m.OnGetAsync(tid);
        return m.ByOwner.ToDictionary(p => p.Key, p => p.Value.Select(t => t.Title).ToArray());
    }

    [Fact]
    public async Task Todos_land_under_their_responsibilitys_owner_and_late_ones_come_first_in_every_timeframe()
    {
        using var db = await SeededAsync();
        foreach (var tid in new[] { "idag", "14", "30", "allt" })
        {
            var l = await ListAsync(db, tid);
            Assert.Equal("sen", l[Owner.Parent1][0]);
            Assert.Equal(["idag"], l[Owner.Parent2]);
            Assert.Equal(["ingen ägare"], l[Owner.Unassigned]);
            Assert.DoesNotContain("klar", l[Owner.Parent1]);
        }
    }

    [Fact]
    public async Task A_todo_after_the_timeframe_is_left_out_and_undated_ones_only_show_in_allt()
    {
        using var db = await SeededAsync();
        Assert.Equal(["sen"], (await ListAsync(db, "idag"))[Owner.Parent1]);
        Assert.Equal(["sen", "om fem dagar"], (await ListAsync(db, "14"))[Owner.Parent1]);
        Assert.Equal(["sen", "om fem dagar", "om tjugo dagar"], (await ListAsync(db, "30"))[Owner.Parent1]);
        Assert.Equal(["sen", "om fem dagar", "om tjugo dagar", "utan datum"], (await ListAsync(db, "allt"))[Owner.Parent1]);
    }
}
