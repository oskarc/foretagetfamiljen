using ForetagetFamiljen.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ForetagetFamiljen.Pages.Kalender;

// Create (no id) or edit (with id) one calendar event.
public class HandelseModel(FamilyDb db) : PageModel
{
    [BindProperty]
    public CalendarEvent Item { get; set; } = new();

    public bool IsNew => RouteData.Values["id"] is null;

    public async Task<IActionResult> OnGetAsync(int? id, DateOnly? datum)
    {
        if (id is null)
        {
            Item.Date = datum ?? Schedule.Today;
            return Page();
        }
        var e = await db.Events.FindAsync(id);
        if (e is null) return NotFound();
        Item = e;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int? id)
    {
        if (Item.End is not null && Item.Start is null)
            ModelState.AddModelError("Item.Start", "Ange en starttid när du anger en sluttid.");
        if (Item.End < Item.Start)
            ModelState.AddModelError("Item.End", "Sluttiden måste vara efter starttiden.");
        if (Item.RepeatWeekly && Item.RepeatYearly)
            ModelState.AddModelError("Item.RepeatYearly", "Välj varje vecka eller varje år, inte båda.");
        if (!ModelState.IsValid) return Page();

        CalendarEvent? e;
        if (id is null) db.Events.Add(e = new CalendarEvent());
        else if ((e = await db.Events.FindAsync(id)) is null) return NotFound();

        e.Title = Item.Title.Trim();
        e.Date = Item.Date;
        e.Start = Item.Start;
        e.End = Item.End;
        e.Who = Item.Who;
        e.RepeatWeekly = Item.RepeatWeekly;
        e.RepeatYearly = Item.RepeatYearly;
        e.Vab = Item.Vab;
        e.Notes = Item.Notes;
        await db.SaveChangesAsync();
        return RedirectToPage("Index", new { datum = Schedule.NextOn(e, Schedule.Today).ToString("yyyy-MM-dd") });
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var e = await db.Events.FindAsync(id);
        if (e is null) return NotFound();
        db.Events.Remove(e);
        await db.SaveChangesAsync();
        return RedirectToPage("Index", new { datum = Schedule.NextOn(e, Schedule.Today).ToString("yyyy-MM-dd") });
    }
}
