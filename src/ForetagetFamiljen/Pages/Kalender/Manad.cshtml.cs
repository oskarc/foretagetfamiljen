using ForetagetFamiljen.Data;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ForetagetFamiljen.Pages.Kalender;

// A month grid (whole weeks, Monday first) with the events of each day.
public class ManadModel(FamilyDb db) : PageModel
{
    public DateOnly Today { get; } = Schedule.Today;
    public DateOnly First { get; private set; }
    public DateOnly Start { get; private set; }
    public int Weeks { get; private set; }
    public List<CalendarEvent> Events { get; private set; } = [];

    public async Task OnGetAsync(DateOnly? datum)
    {
        var d = datum ?? Today;
        First = new DateOnly(d.Year, d.Month, 1);
        Start = Schedule.MondayOf(First);
        var end = Schedule.MondayOf(First.AddMonths(1).AddDays(-1)).AddDays(6);
        Weeks = (end.DayNumber - Start.DayNumber + 1) / 7;
        Events = await db.EventsBetween(Start, end).ToListAsync();
    }
}
