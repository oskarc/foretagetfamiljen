using ForetagetFamiljen.Data;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ForetagetFamiljen.Pages.Moten;

// Both meetings in one place: where each one stands, what the stored meetings say over time, and every meeting held.
public class IndexModel(FamilyDb db) : PageModel
{
    public record Card(MeetingKind Kind, Meeting? Open, DateOnly? Last);

    public DateOnly Today { get; } = Schedule.Today;
    public List<Card> Cards { get; } = [];
    public MeetingTrends Trends { get; private set; } = null!;
    public List<Meeting> History { get; private set; } = []; // closed, newest first, with their notes

    public async Task OnGetAsync()
    {
        foreach (var kind in Enum.GetValues<MeetingKind>())
            Cards.Add(new(kind, await Meetings.OpenAsync(db, kind), await db.Meetings.Where(m => m.Kind == kind && m.Closed)
                .OrderByDescending(m => m.HeldOn).Select(m => (DateOnly?)m.HeldOn).FirstOrDefaultAsync()));

        // All meetings, so the trends know when the first one was; a family holds some sixty a year, without their notes.
        // Thirteen weeks of plans cover the twelve weeks shown, which may end with last week.
        var from = Schedule.MondayOf(Today).AddDays(-7 * MeetingTrends.Weeks);
        Trends = new(await db.Meetings.Where(m => m.Closed).ToListAsync(),
            await db.WeekPlans.Where(p => p.Monday >= from).ToListAsync(), Today);

        // shortcut: only the latest 60 meetings are listed, add paging when a family has held more than that
        History = await db.Meetings.Include(m => m.Notes).Where(m => m.Closed)
            .OrderByDescending(m => m.HeldOn).ThenByDescending(m => m.Id).Take(60).ToListAsync();
    }
}
