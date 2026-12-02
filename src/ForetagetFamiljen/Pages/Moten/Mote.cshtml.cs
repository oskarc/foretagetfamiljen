using ForetagetFamiljen.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ForetagetFamiljen.Pages.Moten;

// One stored meeting to read afterwards. A closed meeting is not edited; it can only be removed.
public class MoteModel(FamilyDb db) : PageModel
{
    public Meeting Meeting { get; private set; } = null!;
    public WeekPlan? Plan { get; private set; } // the week a weekly meeting planned, when a plan was saved

    public async Task<IActionResult> OnGetAsync(int id)
    {
        if (await db.Meetings.Include(m => m.Notes).FirstOrDefaultAsync(m => m.Id == id) is not { } meeting) return NotFound();
        if (!meeting.Closed) return RedirectToPage(meeting.Kind == MeetingKind.Weekly ? "/Veckomote" : "/Manadsmote");
        Meeting = meeting;
        if (meeting.Kind == MeetingKind.Weekly) Plan = await db.WeekPlans.FindAsync(Schedule.PlanWeek(meeting.HeldOn));
        return Page();
    }

    // Only a closed one: an open meeting is cancelled on its own page.
    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        if (await db.Meetings.FirstOrDefaultAsync(m => m.Id == id && m.Closed) is not { } meeting) return NotFound();
        db.Meetings.Remove(meeting); // the database removes its notes
        await db.SaveChangesAsync();
        return RedirectToPage("Index");
    }
}
