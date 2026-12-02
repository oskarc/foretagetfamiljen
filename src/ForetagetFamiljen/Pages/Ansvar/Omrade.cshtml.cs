using ForetagetFamiljen.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ForetagetFamiljen.Pages.Ansvar;

// One area: what it is about, who owns its parts, and each responsibility as a card.
public class OmradeModel(FamilyDb db) : PageModel
{
    public Area Area { get; private set; } = null!;

    public Dictionary<Owner, int> Counts => Area.Responsibilities.GroupBy(r => r.Owner).ToDictionary(g => g.Key, g => g.Count());

    public async Task<IActionResult> OnGetAsync(int id) => await LoadAsync(id) ? Page() : NotFound();

    public async Task<IActionResult> OnPostSaveAsync(int id, [Bind(Prefix = "Area.Guide")] Guide guide)
    {
        if (!ModelState.IsValid) return await LoadAsync(id) ? Page() : NotFound();
        var a = await db.Areas.FindAsync(id);
        if (a is null) return NotFound();
        a.Guide = guide;
        await db.SaveChangesAsync();
        return RedirectToPage(new { id });
    }

    async Task<bool> LoadAsync(int id)
    {
        var area = await db.Areas
            .Include(a => a.Responsibilities.OrderBy(r => r.Id)).ThenInclude(r => r.Todos.Where(t => !t.Done && t.Due != null)) // counted on the cards; undated ones live on each responsibility's page
            .FirstOrDefaultAsync(a => a.Id == id);
        if (area is null) return false;
        Area = area;
        return true;
    }
}
