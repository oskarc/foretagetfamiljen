using ForetagetFamiljen.Data;
using Microsoft.EntityFrameworkCore;

namespace ForetagetFamiljen.Pages;

// The longer meeting once a month, one step at a time: what is coming until the end of next month, and how the responsibilities are shared.
// Its own forms (owner, to-dos) post to other pages and come back here, to the step the stored meeting is on.
public class ManadsmoteModel(FamilyDb db) : MeetingPageModel(db, MeetingKind.Monthly)
{
    public record LateStat(int Id, string Name, int Late, int Total);

    public DateOnly Until => PlanUntil(Today);

    public List<(DateOnly Day, CalendarEvent Event)> Events { get; private set; } = []; // without the weekly repeats
    public List<TodoItem> Todos { get; private set; } = [];
    public Dictionary<Rhythm, Dictionary<Owner, int>> Balance { get; private set; } = [];
    public int UnownedCount { get; private set; }
    public List<Responsibility> Unowned { get; private set; } = []; // only the few to hand out next
    public List<Responsibility> Unwatched { get; private set; } = [];
    public List<LateStat> OftenLate { get; private set; } = [];
    public List<Meeting> WeeklyMeetings { get; private set; } = []; // closed, the last 30 days: what the look-back looks back at
    public Dictionary<Owner, int> Vab { get; private set; } = [];

    // The meeting plans to the end of next month: whichever day it is held, the whole month after it is covered.
    public static DateOnly PlanUntil(DateOnly today) => new DateOnly(today.Year, today.Month, 1).AddMonths(2).AddDays(-1);

    protected override async Task LoadAsync(Meeting meeting)
    {
        Events = Schedule.Special(await Db.EventsBetween(Today, Until).ToListAsync(), Today, Until).ToList();
        // Weekly to-dos are left out like weekly events. What is late already is the weekly meeting's subject.
        Todos = await Db.OpenTodosUntil(Until).Where(t => t.Due >= Today && t.Repeat != Repeat.Weekly).OrderBy(t => t.Due).ToListAsync();

        Balance = await Db.OwnerCountsByRhythmAsync();
        var all = Db.Responsibilities.OrderBy(r => r.Area!.SortOrder).ThenBy(r => r.Id);
        var unowned = await all.Where(r => r.Owner == Owner.Unassigned).ToListAsync();
        UnownedCount = unowned.Count;
        // Most frequent first, sorted in memory: the database stores the rhythm as text. OrderBy is stable, so the area order holds within a rhythm.
        Unowned = unowned.OrderBy(r => r.Rhythm).Take(5).ToList();
        Unwatched = await all.Where(r => r.Owner == Owner.Both && r.Watcher == Owner.Unassigned).ToListAsync();

        OftenLate = await OftenLateAsync(Db, Today);
        var since = Today.AddDays(-30); // the same window as the numbers stored when the meeting is closed
        WeeklyMeetings = await Db.Meetings.Where(m => m.Kind == MeetingKind.Weekly && m.Closed && m.HeldOn > since)
            .OrderBy(m => m.HeldOn).ThenBy(m => m.Id).ToListAsync();
        Vab = await VabThisYearAsync(Db, Today);
    }

    // Responsibilities with at least two late to-dos in the last 90 days. Per responsibility, never per person:
    // it is a sign the responsibility needs to be split, moved or re-dated, not that someone failed.
    public static async Task<List<LateStat>> OftenLateAsync(FamilyDb db, DateOnly today)
    {
        var since = today.AddDays(-90);
        var done = await db.Completions.Include(c => c.Responsibility).Where(c => c.DoneOn > since).ToListAsync();
        return done.GroupBy(c => c.ResponsibilityId)
            .Select(g => new LateStat(g.Key, g.First().Responsibility!.Name, g.Count(c => !c.OnTime), g.Count()))
            .Where(s => s.Late >= 2)
            .OrderByDescending(s => s.Late).ThenBy(s => s.Name).ToList();
    }

    // VAB days so far this calendar year, per parent.
    // shortcut: a repeating VAB event counts once, expand occurrences if anyone ever repeats VAB
    public static Task<Dictionary<Owner, int>> VabThisYearAsync(FamilyDb db, DateOnly today)
    {
        var newYear = new DateOnly(today.Year, 1, 1);
        return db.Events.Where(e => e.Vab && e.Date >= newYear && e.Date <= today)
            .GroupBy(e => e.Who)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);
    }
}
