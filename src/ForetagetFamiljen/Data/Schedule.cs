using Microsoft.AspNetCore.Mvc.Rendering;

namespace ForetagetFamiljen.Data;

public static class Schedule
{
    public static DateOnly Today => DateOnly.FromDateTime(DateTime.Now);

    public static readonly DayOfWeek[] WeekDays =
        [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday];

    // How many routine turns per week each owner has; a turn nobody is set for counts as Unassigned.
    public static Dictionary<Owner, int> RoutineLoad(IEnumerable<Routine> routines) =>
        routines.SelectMany(r => WeekDays.Where(r.RunsOn).Select(r.WhoOn))
            .GroupBy(o => o).ToDictionary(g => g.Key, g => g.Count());

    public static DateOnly MondayOf(DateOnly d) => d.AddDays(-(((int)d.DayOfWeek + 6) % 7));

    // The week a weekly meeting plans, as its Monday: the nearest one, so a meeting from Friday to Sunday plans next week.
    // shortcut: a meeting on Monday to Thursday gets the week already running, add a way to pick the week if that is wrong for the family
    public static DateOnly PlanWeek(DateOnly today) => MondayOf(today.AddDays(3));

    // Next due date when a repeating to-do is done: keeps its rhythm (däckbyte stays in April)
    // and always lands after today, even when it was done late.
    // shortcut: AddMonths clamps day 29-31 to the month's end and the clamped date is saved, so such a to-do drifts earlier; store the anchor day if that bites.
    public static DateOnly Next(DateOnly due, Repeat repeat, DateOnly today)
    {
        var k = 1;
        while (Step(due, repeat, k) <= today) k++;
        return Step(due, repeat, k);
    }

    static DateOnly Step(DateOnly d, Repeat r, int k) => r switch
    {
        Repeat.Weekly => d.AddDays(7 * k),
        Repeat.Monthly => d.AddMonths(k),
        Repeat.Quarterly => d.AddMonths(3 * k),
        Repeat.HalfYearly => d.AddMonths(6 * k),
        Repeat.Yearly => d.AddYears(k),
        _ => throw new ArgumentOutOfRangeException(nameof(r)),
    };

    // A yearly event on 29 February falls on the 28th in other years.
    public static bool OccursOn(CalendarEvent e, DateOnly day) =>
        e.Date == day || day > e.Date && (e.RepeatWeekly && day.DayOfWeek == e.Date.DayOfWeek
            || e.RepeatYearly && day == e.Date.AddYears(day.Year - e.Date.Year));

    public static IEnumerable<CalendarEvent> On(IEnumerable<CalendarEvent> events, DateOnly day) =>
        events.Where(e => OccursOn(e, day)).OrderBy(e => e.Start);

    // The day to open the calendar on for an event. A yearly one entered with the year it began (a birth date)
    // opens on the next time it comes, not in the year it happened.
    public static DateOnly NextOn(CalendarEvent e, DateOnly today)
    {
        if (!e.RepeatYearly || e.Date >= today) return e.Date;
        var years = today.Year - e.Date.Year;
        return e.Date.AddYears(years) is var d && d >= today ? d : e.Date.AddYears(years + 1);
    }

    // What a meeting plans ahead for between two days, each with its day: everything but the weekly repeats,
    // which are known already. A weekly event still shows on the day it starts.
    public static IEnumerable<(DateOnly Day, CalendarEvent Event)> Special(IReadOnlyCollection<CalendarEvent> events, DateOnly from, DateOnly to)
    {
        for (var day = from; day <= to; day = day.AddDays(1))
            foreach (var e in On(events, day))
                if (!e.RepeatWeekly || e.Date == day) yield return (day, e);
    }

    public static string Label(this Repeat r) => r switch
    {
        Repeat.Weekly => "Varje vecka",
        Repeat.Monthly => "Varje månad",
        Repeat.Quarterly => "Var tredje månad",
        Repeat.HalfYearly => "Varje halvår",
        Repeat.Yearly => "Varje år",
        _ => "Upprepas inte",
    };

    public static List<SelectListItem> RepeatOptions() =>
        Enum.GetValues<Repeat>().Select(r => new SelectListItem(r.Label(), r.ToString())).ToList();

    public static string Label(this Rhythm r) => r switch
    {
        Rhythm.Daily => "Varje dag",
        Rhythm.Weekly => "Varje vecka",
        _ => "Då och då",
    };

    public static List<SelectListItem> RhythmOptions() =>
        Enum.GetValues<Rhythm>().Select(r => new SelectListItem(r.Label(), r.ToString())).ToList();
}
