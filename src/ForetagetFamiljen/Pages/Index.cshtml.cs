using System.Globalization;
using ForetagetFamiljen.Data;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ForetagetFamiljen.Pages;

// The dashboard: what needs doing, today's schedule, who carries what and how it is going.
public class IndexModel(FamilyDb db) : PageModel
{
    public record AreaStat(int Id, string Name, Dictionary<Owner, int> Owners, int Total, int Assigned, int Open);

    public DateOnly Today { get; } = Schedule.Today;
    public DateOnly Sunday => Schedule.MondayOf(Today).AddDays(6);
    public int Week => ISOWeek.GetWeekOfYear(Today.ToDateTime(TimeOnly.MinValue));

    public List<TodoItem> Upcoming { get; private set; } = [];
    public List<TodoItem> Undated { get; private set; } = [];
    public List<CalendarEvent> Events { get; private set; } = [];
    public List<Routine> Routines { get; private set; } = [];
    public List<AreaStat> Areas { get; private set; } = [];
    public List<Completion> Recent { get; private set; } = [];
    public WeekPlan? Plan { get; private set; } // this week's, when the weekly meeting saved one

    public List<Meeting> OpenMeetings { get; private set; } = [];

    public Dictionary<Owner, int> Counts { get; private set; } = [];
    public Dictionary<Rhythm, Dictionary<Owner, int>> Balance { get; private set; } = [];

    public int Overdue => Upcoming.Count(t => t.Due < Today);
    public int ThisWeek => Upcoming.Count(t => t.Due >= Today && t.Due <= Sunday);
    public int Done30 { get; private set; }
    public int OnTime30 { get; private set; }

    public async Task OnGetAsync()
    {
        var open = db.Todos.Include(t => t.Responsibility).Where(t => !t.Done);
        Upcoming = await open.Where(t => t.Due <= Today.AddDays(14)).OrderBy(t => t.Due).ToListAsync();
        Undated = await open.Where(t => t.Due == null).OrderBy(t => t.Id).ToListAsync();
        Events = await db.EventsBetween(Today, Today.AddDays(6)).ToListAsync();
        Routines = await db.RoutinesInOrder().ToListAsync();
        Plan = await db.WeekPlans.FindAsync(Schedule.MondayOf(Today));
        OpenMeetings = await db.Meetings.Where(m => !m.Closed).OrderBy(m => m.Id).ToListAsync();
        Counts = await db.OwnerCountsAsync();
        Balance = await db.OwnerCountsByRhythmAsync();

        // Counted for the family as a whole, never per person: lateness next to a name breeds blame.
        var since = Today.AddDays(-30);
        var done = await db.Completions.Where(c => c.DoneOn > since).ToListAsync();
        Done30 = done.Count;
        OnTime30 = done.Count(c => c.OnTime);

        Recent = await db.Completions.Include(c => c.Responsibility)
            .OrderByDescending(c => c.DoneOn).ThenByDescending(c => c.Id).Take(6).ToListAsync();

        var areas = await db.Areas.OrderBy(a => a.SortOrder)
            .Select(a => new
            {
                a.Id,
                a.Name,
                Owners = a.Responsibilities.Select(r => r.Owner).ToList(),
                Open = a.Responsibilities.SelectMany(r => r.Todos).Count(t => !t.Done),
            }).ToListAsync();
        Areas = areas.Select(a => new AreaStat(a.Id, a.Name,
            a.Owners.GroupBy(o => o).ToDictionary(g => g.Key, g => g.Count()),
            a.Owners.Count, a.Owners.Count(o => o != Owner.Unassigned), a.Open)).ToList();
    }
}
