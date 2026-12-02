using ForetagetFamiljen.Data;
using ForetagetFamiljen.Pages;
using Microsoft.EntityFrameworkCore;

namespace ForetagetFamiljen.Tests;

public class ManadsmoteTests
{
    static readonly DateOnly Today = new(2026, 6, 15);

    // An in-memory database lives as long as its connection is open; the context closes it when disposed.
    static FamilyDb NewDb()
    {
        var db = new FamilyDb(new DbContextOptionsBuilder<FamilyDb>().UseSqlite("Data Source=:memory:").Options);
        db.Database.OpenConnection();
        db.Database.Migrate();
        return db;
    }

    // The page only loads its data while a meeting is open.
    static void StartMeeting(FamilyDb db, int step = 0)
    {
        db.Meetings.Add(new Meeting { Kind = MeetingKind.Monthly, HeldOn = Schedule.Today, Step = step });
        db.SaveChanges();
    }

    static int Step(string key) => Array.FindIndex(Meetings.Steps(MeetingKind.Monthly), s => s.Key == key);

    [Fact]
    public async Task Often_late_takes_two_late_completions_within_90_days()
    {
        static Completion Done(int daysAgo, bool late) => new()
        {
            Title = "x",
            DoneOn = Today.AddDays(-daysAgo),
            Due = Today.AddDays(-daysAgo - (late ? 1 : 0)),
        };

        using var db = NewDb();
        db.Areas.Add(new Area
        {
            Name = "Test",
            Responsibilities =
            [
                new() { Name = "Två av tre sena", Completions = [Done(1, late: true), Done(10, late: true), Done(20, late: false)] },
                new() { Name = "En sen", Completions = [Done(1, late: true), Done(2, late: false)] },
                new() { Name = "Sena för länge sedan", Completions = [Done(1, late: true), Done(100, late: true)] },
            ],
        });
        db.SaveChanges();

        var late = Assert.Single(await ManadsmoteModel.OftenLateAsync(db, Today));
        Assert.Equal(("Två av tre sena", 2, 3), (late.Name, late.Late, late.Total));
    }

    [Fact]
    public async Task Unowned_gives_at_most_five_with_the_most_frequent_first()
    {
        using var db = NewDb();
        db.Areas.AddRange(
            new Area
            {
                Name = "Senare område",
                SortOrder = 2,
                Responsibilities = [new() { Name = "dag 2", Rhythm = Rhythm.Daily }, new() { Name = "vecka 4" }],
            },
            new Area
            {
                Name = "Första området",
                SortOrder = 1,
                Responsibilities =
                [
                    new() { Name = "ibland", Rhythm = Rhythm.Sometimes },
                    new() { Name = "vecka 1" },
                    new() { Name = "vecka 2" },
                    new() { Name = "dag med ägare", Rhythm = Rhythm.Daily, Owner = Owner.Parent1 },
                    new() { Name = "dag 1", Rhythm = Rhythm.Daily },
                    new() { Name = "vecka 3" },
                ],
            });
        db.SaveChanges();

        StartMeeting(db);
        var page = new ManadsmoteModel(db);
        await page.OnGetAsync();

        Assert.Equal(7, page.UnownedCount);
        Assert.Equal(["dag 1", "dag 2", "vecka 1", "vecka 2", "vecka 3"], page.Unowned.Select(r => r.Name));
    }

    [Fact]
    public async Task Month_ahead_has_the_yearly_days_and_one_offs_but_not_the_weekly_repeats()
    {
        // To the end of next month, whichever day the meeting is held.
        Assert.Equal(new DateOnly(2027, 1, 31), ManadsmoteModel.PlanUntil(new(2026, 12, 1)));
        Assert.Equal(new DateOnly(2027, 2, 28), ManadsmoteModel.PlanUntil(new(2027, 1, 31)));

        using var db = NewDb();
        var today = Schedule.Today;
        var born = today.AddDays(10).AddYears(-3);
        db.Events.AddRange(
            new CalendarEvent { Title = "Farmor fyller år", Date = born, RepeatYearly = true },
            new CalendarEvent { Title = "Simning", Date = today.AddDays(-7), RepeatWeekly = true },
            new CalendarEvent { Title = "Kalas", Date = today.AddDays(3) });
        db.Areas.Add(new Area
        {
            Name = "Test",
            Responsibilities =
            [
                new()
                {
                    Name = "Presenter",
                    Todos =
                    [
                        new() { Title = "Köpa present", Due = today.AddDays(5) },
                        new() { Title = "Veckostäd", Due = today.AddDays(2), Repeat = Repeat.Weekly },
                        new() { Title = "Försenat", Due = today.AddDays(-1) },
                        new() { Title = "Redan klart", Due = today.AddDays(4), Done = true },
                    ],
                },
            ],
        });
        db.SaveChanges();

        StartMeeting(db);
        var page = new ManadsmoteModel(db);
        await page.OnGetAsync();
        Assert.Equal([(today.AddDays(3), "Kalas"), (born.AddYears(3), "Farmor fyller år")], page.Events.Select(x => (x.Day, x.Event.Title)));
        Assert.Equal(["Köpa present"], page.Todos.Select(t => t.Title));
    }

    [Fact]
    public async Task Look_back_lists_the_closed_weekly_meetings_of_the_last_30_days()
    {
        using var db = NewDb();
        var today = Schedule.Today;
        db.Meetings.AddRange(
            new Meeting { Kind = MeetingKind.Weekly, HeldOn = today.AddDays(-3), Closed = true },
            new Meeting { Kind = MeetingKind.Weekly, HeldOn = today.AddDays(-10), Closed = true },
            new Meeting { Kind = MeetingKind.Weekly, HeldOn = today.AddDays(-40), Closed = true },
            new Meeting { Kind = MeetingKind.Weekly, HeldOn = today },
            new Meeting { Kind = MeetingKind.Monthly, HeldOn = today.AddDays(-5), Closed = true });
        db.SaveChanges();

        StartMeeting(db);
        var page = new ManadsmoteModel(db);
        await page.OnGetAsync();

        Assert.Equal([today.AddDays(-10), today.AddDays(-3)], page.WeeklyMeetings.Select(m => m.HeldOn));
    }

    [Fact]
    public async Task Vab_counts_this_years_vab_events_up_to_today_per_parent()
    {
        using var db = NewDb();
        db.Events.AddRange(
            new CalendarEvent { Title = "VAB", Vab = true, Who = Owner.Parent1, Date = new(2026, 1, 1) },
            new CalendarEvent { Title = "VAB", Vab = true, Who = Owner.Parent1, Date = Today },
            new CalendarEvent { Title = "VAB varje vecka", Vab = true, Who = Owner.Parent2, Date = new(2026, 3, 3), RepeatWeekly = true }, // counts once
            new CalendarEvent { Title = "VAB förra året", Vab = true, Who = Owner.Parent2, Date = new(2025, 12, 31) },
            new CalendarEvent { Title = "VAB imorgon", Vab = true, Who = Owner.Parent2, Date = Today.AddDays(1) },
            new CalendarEvent { Title = "Tandläkare", Who = Owner.Parent2, Date = new(2026, 2, 2) });
        db.SaveChanges();

        var vab = await ManadsmoteModel.VabThisYearAsync(db, Today);
        Assert.Equal(2, vab[Owner.Parent1]);
        Assert.Equal(1, vab[Owner.Parent2]);
        Assert.Equal(2, vab.Count);
    }

    [Fact]
    public async Task A_monthly_meeting_is_walked_through_and_closing_stores_note_answer_and_numbers()
    {
        using var db = NewDb();
        db.Areas.Add(new Area
        {
            Name = "Test",
            Responsibilities = [new() { Name = "A", Owner = Owner.Parent1 }, new() { Name = "B" }],
        });
        db.SaveChanges();
        int tillbaka = Step("tillbaka"), avslut = Step("avslut");

        await new ManadsmoteModel(db).OnPostStartAsync();
        await new ManadsmoteModel(db) { Note = "Städningen sprack", Followed = Followed.Partly }.OnPostGoAsync(tillbaka, avslut);
        await new ManadsmoteModel(db) { Feel1 = Feel.Good, Feel2 = Feel.Okay }.OnPostCloseAsync(avslut);

        db.ChangeTracker.Clear();
        var saved = db.Meetings.Include(m => m.Notes).Single();
        Assert.True(saved.Closed);
        Assert.Equal(MeetingKind.Monthly, saved.Kind);
        Assert.Equal(("Städningen sprack", Followed.Partly), (Assert.Single(saved.Notes).Text, saved.Followed));
        Assert.Equal((Feel.Good, Feel.Okay), (saved.Feel1, saved.Feel2));
        Assert.Equal((1, 1), (saved.Owned1, saved.Unowned));
    }
}
