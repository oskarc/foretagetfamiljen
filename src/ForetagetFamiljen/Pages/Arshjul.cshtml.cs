using ForetagetFamiljen.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ForetagetFamiljen.Pages;

// "Årshjul": everything that recurs, by how often it comes back, plus suggested yearly reminders
// that can be added as a to-do under their responsibility with one click.
public class ArshjulModel(FamilyDb db) : PageModel
{
    // Index is the item's place in Arshjul.Items. Due is the date the to-do would get.
    // ResponsibilityId is null when the responsibility was renamed or removed; Added = it already is an open to-do there.
    public record Row(int Index, Arshjul.Item Item, DateOnly? Due, int? ResponsibilityId, bool Added);

    // One recurring thing. Day is the day of the month, or 0-6 from Monday in Weekly. Page and Id: where it is edited.
    // Note: the repeat label in Months, the responsibility's name in Monthly and Weekly.
    public record Entry(int Day, TimeOnly? Time, string Title, Owner Who, string Page, int Id, string? Note);

    public List<Row> Rows { get; private set; } = [];
    public List<Entry>[] Months { get; private set; } = []; // [0] = January
    public List<Entry> Monthly { get; private set; } = [];
    public List<Entry> Weekly { get; private set; } = [];
    public List<Routine> Daily { get; private set; } = [];

    public async Task OnGetAsync()
    {
        var today = Schedule.Today;
        var names = Arshjul.Items.Select(i => i.Responsibility).Distinct().ToList();
        var found = await db.Responsibilities.Where(r => names.Contains(r.Name)).OrderBy(r => r.Id)
            .Include(r => r.Todos.Where(t => !t.Done)).ToListAsync();
        // Dated items in calendar order from this month on, then the ones without a day.
        Rows = Arshjul.Items.Select((item, i) =>
            {
                var r = found.FirstOrDefault(x => x.Name == item.Responsibility);
                return new Row(i, item, item.Date is { } d ? Arshjul.Next(d, today) : null, r?.Id, r?.Todos.Any(t => t.Title == item.Title) == true);
            })
            .OrderBy(x => x.Item.Date is null)
            .ThenBy(x => x.Item.Date is { } d ? (d.Month - today.Month + 12) % 12 : 0)
            .ThenBy(x => x.Item.Date?.Day)
            .ToList();

        var todos = await db.Todos.Include(t => t.Responsibility)
            .Where(t => !t.Done && t.Due != null && t.Repeat != Repeat.None).ToListAsync();
        var events = await db.Events.Where(e => e.RepeatWeekly || e.RepeatYearly).ToListAsync();
        Entry Todo(TodoItem t, int day, string? note) =>
            new(day, null, t.Title, t.Responsibility!.Owner, "/Ansvar/Detalj", t.ResponsibilityId, note);
        Entry Event(CalendarEvent e, int day) => new(day, e.Start, e.Title, e.Who, "/Kalender/Handelse", e.Id, null);
        static int FromMonday(DateOnly d) => ((int)d.DayOfWeek + 6) % 7;

        // A yearly event keeps its own day, 29 February included.
        var year = events.Where(e => e.RepeatYearly).Select(e => (e.Date.Month, Entry: Event(e, e.Date.Day)))
            .Concat(todos.SelectMany(t => Arshjul.Months(t.Due!.Value.Month, t.Repeat).Select(m => (Month: m,
                // Day 31 in a 30-day month shows on its last day, where Schedule.Next moves it.
                Entry: Todo(t, Math.Min(t.Due!.Value.Day, DateTime.DaysInMonth(2024, m)), t.Repeat == Repeat.Yearly ? null : t.Repeat.Label())))))
            .ToList();
        Months = Enumerable.Range(1, 12)
            .Select(m => year.Where(x => x.Month == m).Select(x => x.Entry).OrderBy(e => e.Day).ThenBy(e => e.Title).ToList())
            .ToArray();
        Monthly = todos.Where(t => t.Repeat == Repeat.Monthly).Select(t => Todo(t, t.Due!.Value.Day, t.Responsibility!.Name))
            .OrderBy(e => e.Day).ThenBy(e => e.Title).ToList();
        Weekly = todos.Where(t => t.Repeat == Repeat.Weekly).Select(t => Todo(t, FromMonday(t.Due!.Value), t.Responsibility!.Name))
            .Concat(events.Where(e => e.RepeatWeekly).Select(e => Event(e, FromMonday(e.Date))))
            .OrderBy(e => e.Day).ThenBy(e => e.Time).ThenBy(e => e.Title).ToList();
        Daily = await db.RoutinesInOrder().ToListAsync();
    }

    public async Task<IActionResult> OnPostAddAsync(int index)
    {
        if (index < 0 || index >= Arshjul.Items.Length) return NotFound();
        var item = Arshjul.Items[index];
        var r = await db.Responsibilities.OrderBy(x => x.Id).FirstOrDefaultAsync(x => x.Name == item.Responsibility);
        // Nowhere to add it, or already there (a double click, a second tab): the page says which when it reloads.
        if (r is not null && !await db.Todos.AnyAsync(t => t.ResponsibilityId == r.Id && !t.Done && t.Title == item.Title))
        {
            DateOnly? due = item.Date is { } d ? Arshjul.Next(d, Schedule.Today) : null;
            db.Todos.Add(new TodoItem { ResponsibilityId = r.Id, Title = item.Title, Due = due, Repeat = due is null ? Repeat.None : Repeat.Yearly });
            await db.SaveChangesAsync();
        }
        return RedirectToPage(null, null, fragment: $"p{index}");
    }
}
