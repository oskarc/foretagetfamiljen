using ForetagetFamiljen.Data;
using ForetagetFamiljen.Pages;
using Microsoft.EntityFrameworkCore;

namespace ForetagetFamiljen.Tests;

public class ArshjulTests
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
    public void Months_follow_the_repeat_from_the_due_month()
    {
        Assert.Equal([5], Arshjul.Months(5, Repeat.Yearly));
        Assert.Equal([3, 9], Arshjul.Months(9, Repeat.HalfYearly));
        Assert.Equal([1, 4, 7, 10], Arshjul.Months(1, Repeat.Quarterly));
        Assert.Equal([2, 5, 8, 11], Arshjul.Months(11, Repeat.Quarterly)); // wraps past December
        Assert.Empty(Arshjul.Months(3, Repeat.Monthly));
        Assert.Empty(Arshjul.Months(3, Repeat.Weekly));
        Assert.Empty(Arshjul.Months(3, Repeat.None));
    }

    [Fact]
    public async Task Page_puts_each_recurring_thing_in_one_place()
    {
        using var db = NewDb();
        db.Areas.Add(new Area
        {
            Name = "Test",
            Responsibilities =
            [
                new() { Name = "Hem", Owner = Owner.Parent1, Todos =
                [
                    new() { Title = "Byt filter", Due = new(2026, 11, 15), Repeat = Repeat.Quarterly },
                    new() { Title = "Betala hyran", Due = new(2026, 12, 26), Repeat = Repeat.Monthly },
                    new() { Title = "Släng sopor", Due = new(2026, 12, 3), Repeat = Repeat.Weekly }, // a Thursday
                    new() { Title = "Klar sak", Due = new(2026, 6, 1), Repeat = Repeat.Yearly, Done = true },
                    new() { Title = "En gång", Due = new(2026, 6, 1) },
                ] },
            ],
        });
        db.Events.AddRange(
            new CalendarEvent { Title = "Skottårsbarn", Date = new(2020, 2, 29), Who = Owner.Parent2, RepeatYearly = true },
            new CalendarEvent { Title = "Simning", Date = new(2026, 11, 30), Start = new(17, 0), Who = Owner.Both, RepeatWeekly = true }, // a Monday
            new CalendarEvent { Title = "Tandläkare", Date = new(2026, 6, 1) });
        db.SaveChanges();
        var page = new ArshjulModel(db);

        await page.OnGetAsync();

        var inYear = page.Months.SelectMany((list, i) => list.Select(e => (Month: i + 1, e.Day, e.Title))).ToList();
        Assert.Equal(
            [(2, 15, "Byt filter"), (2, 29, "Skottårsbarn"), (5, 15, "Byt filter"), (8, 15, "Byt filter"), (11, 15, "Byt filter")],
            inYear);
        Assert.Equal(Owner.Parent2, page.Months[1].Single(e => e.Title == "Skottårsbarn").Who);
        Assert.Equal(("Betala hyran", 26), page.Monthly.Select(e => (e.Title, e.Day)).Single());
        Assert.Equal([("Simning", 0), ("Släng sopor", 3)], page.Weekly.Select(e => (e.Title, e.Day)));
        Assert.Equal(4, page.Daily.Count);
    }
}
