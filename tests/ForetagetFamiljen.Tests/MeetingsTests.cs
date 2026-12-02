using ForetagetFamiljen.Data;
using ForetagetFamiljen.Pages;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ForetagetFamiljen.Tests;

public class MeetingsTests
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

    [Fact]
    public async Task Starting_twice_continues_the_open_meeting_and_each_kind_has_its_own()
    {
        using var db = NewDb();
        var first = await Meetings.StartAsync(db, MeetingKind.Weekly, Today);
        var again = await Meetings.StartAsync(db, MeetingKind.Weekly, Today.AddDays(1));
        var monthly = await Meetings.StartAsync(db, MeetingKind.Monthly, Today);

        Assert.Equal((first.Id, Today), (again.Id, again.HeldOn));
        Assert.NotEqual(first.Id, monthly.Id);
        Assert.Equal(2, db.Meetings.Count());
    }

    [Fact]
    public async Task A_step_has_one_note_and_an_empty_one_removes_it()
    {
        using var db = NewDb();
        var meeting = await Meetings.StartAsync(db, MeetingKind.Weekly, Today);
        await Meetings.SaveNoteAsync(db, meeting, "tack", " Tack för maten ");
        await Meetings.SaveNoteAsync(db, meeting, "tack", "Tack för hämtningarna");
        await Meetings.SaveNoteAsync(db, meeting, "plan", "Handla på lördag");

        Assert.Equal([("plan", "Handla på lördag"), ("tack", "Tack för hämtningarna")],
            db.MeetingNotes.AsNoTracking().OrderBy(n => n.Step).AsEnumerable().Select(n => (n.Step, n.Text)));

        await Meetings.SaveNoteAsync(db, meeting, "tack", "  ");
        await Meetings.SaveNoteAsync(db, meeting, "vecka", null);

        Assert.Equal("plan", Assert.Single(db.MeetingNotes.AsNoTracking()).Step);
        Assert.Equal("plan", Assert.Single(meeting.Notes).Step);
    }

    [Fact]
    public async Task Closing_stores_the_numbers_of_that_day_and_the_meeting_is_no_longer_open()
    {
        using var db = NewDb();
        db.Areas.Add(new Area
        {
            Name = "Test",
            Responsibilities =
            [
                new()
                {
                    Name = "Mat",
                    Owner = Owner.Parent1,
                    Completions =
                    [
                        new() { Title = "i tid", DoneOn = Today.AddDays(-1), Due = Today.AddDays(-1) },
                        new() { Title = "sen", DoneOn = Today.AddDays(-6), Due = Today.AddDays(-8) },
                        new() { Title = "utan datum", DoneOn = Today },
                        // The day of the meeting a week ago belongs to that meeting.
                        new() { Title = "sen förra veckan", DoneOn = Today.AddDays(-7), Due = Today.AddDays(-9) },
                        new() { Title = "för länge sedan", DoneOn = Today.AddDays(-30) },
                    ],
                    Todos =
                    [
                        new() { Title = "försenat", Due = Today.AddDays(-1) },
                        new() { Title = "idag", Due = Today },
                        new() { Title = "klart", Due = Today.AddDays(-3), Done = true },
                        new() { Title = "utan datum" },
                    ],
                },
                new() { Name = "Tvätt", Owner = Owner.Parent1 },
                new() { Name = "Bil", Owner = Owner.Parent2 },
                new() { Name = "Ekonomi", Owner = Owner.Both },
                new() { Name = "Trädgård" },
                new() { Name = "Förråd" },
            ],
        });
        db.SaveChanges();

        // Started two days ago and closed today: the numbers are today's.
        await Meetings.CloseAsync(db, await Meetings.StartAsync(db, MeetingKind.Weekly, Today.AddDays(-2)), Today);
        await Meetings.CloseAsync(db, await Meetings.StartAsync(db, MeetingKind.Monthly, Today), Today);

        Assert.Null(await Meetings.OpenAsync(db, MeetingKind.Weekly));
        Assert.Null(await Meetings.OpenAsync(db, MeetingKind.Monthly));
        var weekly = db.Meetings.AsNoTracking().Single(m => m.Kind == MeetingKind.Weekly);
        Assert.True(weekly.Closed);
        Assert.Equal((3, 1, 1), (weekly.DoneCount, weekly.LateCount, weekly.OverdueCount));
        Assert.Equal((2, 1, 1, 2), (weekly.Owned1, weekly.Owned2, weekly.OwnedBoth, weekly.Unowned));
        // The monthly meeting looks 30 days back.
        var monthly = db.Meetings.AsNoTracking().Single(m => m.Kind == MeetingKind.Monthly);
        Assert.Equal((4, 2, 1), (monthly.DoneCount, monthly.LateCount, monthly.OverdueCount));
    }

    [Fact]
    public async Task Cancelling_removes_the_meeting_and_its_notes()
    {
        using var db = NewDb();
        await Meetings.SaveNoteAsync(db, await Meetings.StartAsync(db, MeetingKind.Weekly, Today), "tack", "Tack");
        await Meetings.SaveNoteAsync(db, await Meetings.StartAsync(db, MeetingKind.Monthly, Today), "tack", "Tack");
        db.ChangeTracker.Clear(); // as in a new request

        Assert.IsType<RedirectToPageResult>(await new VeckomoteModel(db).OnPostCancelAsync());
        Assert.Equal(MeetingKind.Monthly, Assert.Single(db.Meetings.AsNoTracking()).Kind);
        Assert.Single(db.MeetingNotes.AsNoTracking());

        // The database removes the notes too when a meeting is deleted without them loaded.
        db.ChangeTracker.Clear();
        db.Meetings.Remove(db.Meetings.Single());
        db.SaveChanges();
        Assert.Empty(db.MeetingNotes.AsNoTracking());
    }
}
