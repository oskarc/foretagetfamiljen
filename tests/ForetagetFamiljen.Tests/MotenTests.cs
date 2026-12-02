using ForetagetFamiljen.Data;
using ForetagetFamiljen.Pages.Moten;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ForetagetFamiljen.Tests;

public class MotenTests
{
    static readonly DateOnly Today = new(2026, 12, 1); // a Tuesday; its week starts Monday 30 November

    // An in-memory database lives as long as its connection is open; the context closes it when disposed.
    static FamilyDb NewDb()
    {
        var db = new FamilyDb(new DbContextOptionsBuilder<FamilyDb>().UseSqlite("Data Source=:memory:").Options);
        db.Database.OpenConnection();
        db.Database.Migrate();
        return db;
    }

    static Meeting Weekly(DateOnly day, Followed? followed = null, int unowned = 0) =>
        new() { Kind = MeetingKind.Weekly, HeldOn = day, Closed = true, Followed = followed, Unowned = unowned };

    [Fact]
    public void The_weeks_shown_end_with_last_week_until_this_weeks_meeting_is_held()
    {
        var meetings = new List<Meeting>
        {
            Weekly(new(2026, 9, 6)), // a Sunday in the week before the twelve shown
            Weekly(new(2026, 11, 10)),
            Weekly(new(2026, 11, 15)), // the same week as the one before: counts once
            Weekly(new(2026, 11, 29)), // a Sunday: belongs to the week that started on 23 November
            new() { Kind = MeetingKind.Weekly, HeldOn = Today }, // started, not closed
            new() { Kind = MeetingKind.Monthly, HeldOn = new(2026, 11, 2), Closed = true }, // a monthly one is not a weekly meeting
        };

        var t = new MeetingTrends(meetings, [], Today);

        Assert.Equal(12, t.WeeksHeld.Count);
        Assert.Equal(new DateOnly(2026, 9, 7), t.Since);
        Assert.Equal(new DateOnly(2026, 11, 23), t.WeeksHeld[^1].Monday);
        Assert.Equal([new DateOnly(2026, 11, 9), new DateOnly(2026, 11, 23)], t.WeeksHeld.Where(w => w.Held).Select(w => w.Monday));
        Assert.False(t.WeeksHeld.Single(w => w.Monday == new DateOnly(2026, 11, 16)).Held);
        Assert.Equal(4, t.Meetings.Count); // the open one and the one before Since are left out
        Assert.Equal(3, t.Weekly.Count);

        // Once this week's meeting is held, the twelve weeks end with this week.
        meetings.Add(Weekly(Today));
        t = new MeetingTrends(meetings, [], Today);
        Assert.Equal((new DateOnly(2026, 11, 30), true), t.WeeksHeld[^1]);
        Assert.Equal(new DateOnly(2026, 9, 14), t.Since);
    }

    [Fact]
    public void The_weeks_before_the_first_meeting_are_not_shown_as_missed()
    {
        var t = new MeetingTrends([Weekly(new(2026, 11, 15)), Weekly(new(2026, 11, 29))], [], Today);
        Assert.Equal([(new DateOnly(2026, 11, 9), true), (new DateOnly(2026, 11, 16), false), (new DateOnly(2026, 11, 23), true)], t.WeeksHeld);
        Assert.Equal("Veckomöte 2 av 3 veckor sedan ni började spara möten.", t.HeldSentence);

        // A first meeting this week, monthly: this week is shown, without a weekly meeting yet.
        t = new MeetingTrends([new() { Kind = MeetingKind.Monthly, HeldOn = Today, Closed = true }], [], Today);
        Assert.Equal([(new DateOnly(2026, 11, 30), false)], t.WeeksHeld);
        Assert.Equal("Veckomöte 0 av 1 vecka sedan ni började spara möten.", t.HeldSentence);
    }

    [Fact]
    public void Answers_are_counted_in_words_and_the_split_compares_the_first_meeting_with_the_last()
    {
        var t = new MeetingTrends(
        [
            Weekly(new(2026, 11, 29), Followed.Yes, unowned: 12),
            Weekly(new(2026, 10, 4), Followed.Partly, unowned: 38),
            Weekly(new(2026, 10, 11), unowned: 30),
            Weekly(new(2026, 11, 8), Followed.Yes, unowned: 20),
        ], [], Today);

        Assert.Equal("ja 2, delvis 1, nej 0",
            MeetingTrends.Tally(t.Weekly.Where(m => m.Followed is not null).Select(m => m.Followed!.Value), f => f.Label()));
        Assert.StartsWith("Ej fördelat har gått från 38 till 12 sedan", t.SplitSentence);
        Assert.Equal("är kvar på 5", MeetingTrends.Change(5, 5));
        Assert.Equal("Ej fördelat var 7 när mötet avslutades.", new MeetingTrends([Weekly(Today, unowned: 7)], [], Today).SplitSentence);
    }

    [Fact]
    public void Week_plans_count_who_was_named_and_leave_out_nobody()
    {
        var t = new MeetingTrends([], [
            new() { Monday = new(2026, 11, 30), Shopper = Owner.Parent1, Weekend = Owner.Parent2 },
            new() { Monday = new(2026, 11, 23), Shopper = Owner.Parent1 },
            new() { Monday = new(2026, 8, 3), Shopper = Owner.Parent2 }, // before the weeks shown
        ], Today);

        Assert.Equal(new Dictionary<Owner, int> { [Owner.Parent1] = 2 }, t.Shoppers);
        Assert.Equal(new Dictionary<Owner, int> { [Owner.Parent2] = 1 }, t.Weekends);
    }

    [Fact]
    public async Task The_hub_with_no_meetings_shows_both_kinds_and_nothing_held()
    {
        using var db = NewDb();
        var page = new IndexModel(db);
        await page.OnGetAsync();

        Assert.Equal([MeetingKind.Weekly, MeetingKind.Monthly], page.Cards.Select(c => c.Kind));
        Assert.All(page.Cards, c => Assert.True(c.Open is null && c.Last is null));
        Assert.Empty(page.Trends.Meetings);
        Assert.DoesNotContain(page.Trends.WeeksHeld, w => w.Held);
        Assert.Empty(page.History);
    }

    [Fact]
    public async Task A_meeting_page_is_missing_for_an_unknown_id_and_sends_an_open_meeting_to_its_meeting_page()
    {
        using var db = NewDb();
        var open = new Meeting { Kind = MeetingKind.Monthly, HeldOn = Today };
        db.Meetings.Add(open);
        db.SaveChanges();

        Assert.IsType<NotFoundResult>(await new MoteModel(db).OnGetAsync(open.Id + 1));
        Assert.Equal("/Manadsmote", Assert.IsType<RedirectToPageResult>(await new MoteModel(db).OnGetAsync(open.Id)).PageName);
        // An open meeting is cancelled on its own page, not removed from here.
        Assert.IsType<NotFoundResult>(await new MoteModel(db).OnPostDeleteAsync(open.Id));
        Assert.Single(db.Meetings);
    }

    [Fact]
    public async Task Deleting_a_meeting_removes_it_and_its_notes()
    {
        using var db = NewDb();
        var keep = Weekly(Today.AddDays(-7));
        var gone = Weekly(Today);
        gone.Notes.Add(new() { Step = "tack", Text = "Tack" });
        keep.Notes.Add(new() { Step = "tack", Text = "Kvar" });
        db.Meetings.AddRange(keep, gone);
        db.SaveChanges();
        db.ChangeTracker.Clear(); // as in a new request

        var page = new MoteModel(db);
        Assert.IsType<PageResult>(await page.OnGetAsync(gone.Id));
        Assert.Equal("tack", Assert.Single(page.Meeting.Notes).Step);

        db.ChangeTracker.Clear();
        Assert.Equal("Index", Assert.IsType<RedirectToPageResult>(await new MoteModel(db).OnPostDeleteAsync(gone.Id)).PageName);
        Assert.Equal(keep.Id, Assert.Single(db.Meetings.AsNoTracking()).Id);
        Assert.Equal("Kvar", Assert.Single(db.MeetingNotes.AsNoTracking()).Text);
    }
}
