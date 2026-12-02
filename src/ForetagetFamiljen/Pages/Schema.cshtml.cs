using ForetagetFamiljen.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ForetagetFamiljen.Pages;

// Who does each routine (lämning, nattning, or one the family adds) on each weekday.
// shortcut: one fixed week that repeats; swaps for a single date go in the calendar as an event, add per-date overrides if that gets common.
public class SchemaModel(FamilyDb db) : PageModel
{
    public List<Routine> Routines { get; private set; } = [];

    // The "Ny rutin" form. Checked in OnPostAddAsync: validation attributes here would also fail the schedule form's posts.
    [BindProperty] public string? NewName { get; set; }
    [BindProperty] public TimeOnly? NewTime { get; set; }
    [BindProperty] public bool NewWeekdaysOnly { get; set; }

    public async Task OnGetAsync() => Routines = await db.RoutinesInOrder().ToListAsync();

    // Field names are who[routineId-day] and time[routineId]; anything that does not match a routine is rejected.
    public async Task<IActionResult> OnPostAsync(Dictionary<string, Owner> who, Dictionary<int, TimeOnly?> time)
    {
        if (!ModelState.IsValid) return BadRequest();
        var routines = await db.Routines.Include(r => r.Slots).ToDictionaryAsync(r => r.Id);
        foreach (var (key, owner) in who)
        {
            var parts = key.Split('-');
            if (parts.Length != 2 || !int.TryParse(parts[0], out var id) || !int.TryParse(parts[1], out var d)
                || d is < 0 or > 6 || !routines.TryGetValue(id, out var r)) return BadRequest();
            var slot = r.Slots.FirstOrDefault(s => s.Day == (DayOfWeek)d);
            if (slot is null) r.Slots.Add(new RoutineSlot { Day = (DayOfWeek)d, Who = owner });
            else slot.Who = owner;
        }
        foreach (var (id, t) in time)
        {
            if (!routines.TryGetValue(id, out var r)) return BadRequest();
            r.Time = t;
        }
        await db.SaveChangesAsync();
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostAddAsync()
    {
        var name = NewName?.Trim();
        if (string.IsNullOrEmpty(name)) ModelState.AddModelError(nameof(NewName), "Ange ett namn.");
        else if (name.Length > 100) ModelState.AddModelError(nameof(NewName), "Högst 100 tecken.");
        if (!ModelState.IsValid)
        {
            await OnGetAsync();
            return Page();
        }
        db.Routines.Add(new Routine { Name = name!, Time = NewTime, WeekdaysOnly = NewWeekdaysOnly });
        await db.SaveChangesAsync();
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var r = await db.Routines.FindAsync(id);
        if (r is null) return NotFound();
        db.Routines.Remove(r); // its slots go with it: the foreign key cascades in the database
        await db.SaveChangesAsync();
        return RedirectToPage();
    }
}
