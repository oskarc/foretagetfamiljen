using System.Globalization;
using ForetagetFamiljen.Data;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ForetagetFamiljen.Pages.Kalender;

public class IndexModel(FamilyDb db) : PageModel
{
    public DateOnly Today { get; } = Schedule.Today;
    public DateOnly Monday { get; private set; }
    public int Week => ISOWeek.GetWeekOfYear(Monday.ToDateTime(TimeOnly.MinValue));
    public List<CalendarEvent> Events { get; private set; } = [];
    public List<Routine> Routines { get; private set; } = [];

    public async Task OnGetAsync(DateOnly? datum)
    {
        Monday = Schedule.MondayOf(datum ?? Today);
        var sunday = Monday.AddDays(6);
        Events = await db.EventsBetween(Monday, sunday).ToListAsync();
        Routines = await db.RoutinesInOrder().ToListAsync();
    }
}
