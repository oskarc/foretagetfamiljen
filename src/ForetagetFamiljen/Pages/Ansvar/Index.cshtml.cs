using ForetagetFamiljen.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ForetagetFamiljen.Pages.Ansvar;

public class IndexModel(FamilyDb db) : PageModel
{
    public List<Area> Areas { get; private set; } = [];
    public Dictionary<Rhythm, Dictionary<Owner, int>> Balance { get; private set; } = [];

    public async Task OnGetAsync()
    {
        Areas = await db.Areas.OrderBy(a => a.SortOrder)
            .Include(a => a.Responsibilities.OrderBy(r => r.Id))
            .ThenInclude(r => r.Todos.Where(t => !t.Done && t.Due != null)) // counted next to each name; undated ones live on its page
            .ToListAsync();
        Balance = await db.OwnerCountsByRhythmAsync();
    }

    // returnUrl: Månadsmöte sets an owner and stays on its own page.
    public async Task<IActionResult> OnPostOwnerAsync(int id, Owner owner, string? returnUrl)
    {
        if (!ModelState.IsValid) return BadRequest();
        var r = await db.Responsibilities.FindAsync(id);
        if (r is null) return NotFound();
        r.Owner = owner;
        if (owner != Owner.Both) r.Watcher = Owner.Unassigned; // only a shared responsibility has a watcher
        await db.SaveChangesAsync();
        return returnUrl is not null && Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : Redirect($"{Url.Page("Index")}#a{id}");
    }

    public async Task<IActionResult> OnPostAddAsync(int areaId, string? name)
    {
        name = name?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > 200) return BadRequest();
        if (!await db.Areas.AnyAsync(a => a.Id == areaId)) return NotFound();
        var r = new Responsibility { AreaId = areaId, Name = name };
        db.Responsibilities.Add(r);
        await db.SaveChangesAsync();
        return Redirect($"{Url.Page("Index")}#a{r.Id}");
    }
}
