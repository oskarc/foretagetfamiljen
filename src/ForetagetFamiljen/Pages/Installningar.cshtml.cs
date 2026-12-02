using System.ComponentModel.DataAnnotations;
using ForetagetFamiljen.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ForetagetFamiljen.Pages;

public class InstallningarModel(FamilyDb db) : PageModel
{
    [BindProperty, Required(ErrorMessage = "Ange ett namn."), StringLength(40, ErrorMessage = "Högst {1} tecken.")]
    public string Parent1 { get; set; } = "";

    [BindProperty, Required(ErrorMessage = "Ange ett namn."), StringLength(40, ErrorMessage = "Högst {1} tecken.")]
    public string Parent2 { get; set; } = "";

    [TempData] public bool Saved { get; set; }

    public async Task OnGetAsync()
    {
        var names = await db.People.ToDictionaryAsync(p => p.Id, p => p.Name);
        Parent1 = names.GetValueOrDefault(Owner.Parent1, "");
        Parent2 = names.GetValueOrDefault(Owner.Parent2, "");
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();
        foreach (var p in await db.People.ToListAsync())
            p.Name = (p.Id == Owner.Parent1 ? Parent1 : Parent2).Trim();
        await db.SaveChangesAsync();
        Saved = true;
        return RedirectToPage();
    }
}
