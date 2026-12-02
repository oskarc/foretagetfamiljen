using ForetagetFamiljen.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ForetagetFamiljen.Pages;

// The plan for one week, to change between two weekly meetings. Any date in the address means the week it is in.
public class VeckoplanModel(FamilyDb db) : PageModel
{
    public DateOnly Monday { get; private set; }

    [BindProperty]
    public WeekPlan Plan { get; set; } = new();

    public async Task OnGetAsync(DateOnly? monday)
    {
        Monday = Schedule.MondayOf(monday ?? Schedule.Today);
        Plan = await db.WeekPlans.FindAsync(Monday) ?? new();
    }

    public async Task<IActionResult> OnPostAsync(DateOnly? monday)
    {
        Monday = Schedule.MondayOf(monday ?? Schedule.Today);
        if (!ModelState.IsValid) return Page();

        await db.SetWeekPlanAsync(Monday, Plan);
        await db.SaveChangesAsync();
        return RedirectToPage("/Index");
    }
}
