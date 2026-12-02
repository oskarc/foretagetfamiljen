using ForetagetFamiljen.Data;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ForetagetFamiljen.Pages;

// What each owner has to do within a timeframe. To-dos are listed here, not on the calendars.
public class AttGoraModel(FamilyDb db) : PageModel
{
    // Key in the address, link text, and how the empty state says it ("Inget att göra denna vecka.").
    public static readonly (string Key, string Label, string InWords)[] Choices =
    [
        ("idag", "Idag", "idag"),
        ("vecka", "Denna vecka", "denna vecka"),
        ("14", "14 dagar", "de närmaste 14 dagarna"),
        ("30", "30 dagar", "de närmaste 30 dagarna"),
        ("allt", "Allt", "just nu"),
    ];

    public DateOnly Today { get; } = Schedule.Today;
    public string Tid { get; private set; } = "vecka";
    public DateOnly? Until { get; private set; } // null = no end
    public string InWords => Choices.First(c => c.Key == Tid).InWords;
    public Dictionary<Owner, List<TodoItem>> ByOwner { get; private set; } = [];

    // The last day a timeframe covers; null for "allt". An unknown key gives the default, this week.
    public static DateOnly? EndOf(string? tid, DateOnly today) => tid switch
    {
        "idag" => today,
        "14" => today.AddDays(14),
        "30" => today.AddDays(30),
        "allt" => null,
        _ => Schedule.MondayOf(today).AddDays(6),
    };

    public async Task OnGetAsync(string? tid)
    {
        Tid = Choices.Any(c => c.Key == tid) ? tid! : "vecka";
        Until = EndOf(Tid, Today);
        // Whatever is late has a date before today, so it is always inside the end date.
        var open = db.Todos.Include(t => t.Responsibility).Where(t => !t.Done);
        if (Until is { } end) open = open.Where(t => t.Due != null && t.Due <= end);
        // Sorted here: SQLite puts undated first, and they should come last.
        var todos = (await open.ToListAsync()).OrderBy(t => t.Due is null).ThenBy(t => t.Due).ThenBy(t => t.Id);
        ByOwner = todos.GroupBy(t => t.Responsibility!.Owner).ToDictionary(g => g.Key, g => g.ToList());
    }
}
