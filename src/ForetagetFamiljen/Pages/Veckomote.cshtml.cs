using System.Globalization;
using ForetagetFamiljen.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ForetagetFamiljen.Pages;

// The weekly meeting the two parents hold together, one step at a time: a look back, what is coming and the plan for the week.
// How the responsibilities are shared belongs to the monthly meeting.
public class VeckomoteModel(FamilyDb db) : MeetingPageModel(db, MeetingKind.Weekly)
{
    public int Week => WeekOf(Today);

    // The week the meeting plans is fixed by the day it started, so a meeting finished a few days later still plans the same week.
    public DateOnly PlanMonday => Schedule.PlanWeek(Meeting?.HeldOn ?? Today);

    [BindProperty]
    public WeekPlan Plan { get; set; } = new();
    public WeekPlan? LastPlan { get; private set; } // the week before, for the look back
    public List<Completion> Done { get; private set; } = [];
    public List<TodoItem> Overdue { get; private set; } = [];
    public List<TodoItem> Coming { get; private set; } = [];
    public List<TodoItem> Ahead { get; private set; } = []; // due in the week after the coming one
    public List<CalendarEvent> Events { get; private set; } = []; // from today and two weeks on
    public Dictionary<Owner, int> Turns { get; private set; } = [];

    public static int WeekOf(DateOnly d) => ISOWeek.GetWeekOfYear(d.ToDateTime(TimeOnly.MinValue));

    protected override async Task LoadAsync(Meeting meeting)
    {
        // Both windows include the same weekday a week away, so nothing falls between two meetings.
        var weekAgo = Today.AddDays(-7);
        var inAWeek = Today.AddDays(7);
        var inTwoWeeks = Today.AddDays(14);

        Plan = await Db.WeekPlans.FindAsync(PlanMonday) ?? new();
        LastPlan = await Db.WeekPlans.FindAsync(PlanMonday.AddDays(-7));

        Done = await Db.Completions.Include(c => c.Responsibility).Where(c => c.DoneOn >= weekAgo)
            .OrderByDescending(c => c.DoneOn).ThenByDescending(c => c.Id).ToListAsync();
        var todos = await Db.OpenTodosUntil(inTwoWeeks).OrderBy(t => t.Due).ToListAsync();
        Overdue = todos.Where(t => t.Due < Today).ToList();
        Coming = todos.Where(t => t.Due >= Today && t.Due <= inAWeek).ToList();
        Ahead = todos.Where(t => t.Due > inAWeek).ToList();
        Events = await Db.EventsBetween(Today, inTwoWeeks).ToListAsync();
        Turns = Schedule.RoutineLoad(await Db.RoutinesInOrder().ToListAsync());
    }

    // The plan fields are only in the form on the plan step; on any other step there is nothing to save.
    protected override async Task SaveStepAsync(Meeting meeting)
    {
        if (Current.Key == "plan") await Db.SetWeekPlanAsync(PlanMonday, Plan);
    }
}
