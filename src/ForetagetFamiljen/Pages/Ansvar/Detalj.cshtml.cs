using ForetagetFamiljen.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ForetagetFamiljen.Pages.Ansvar;

// One responsibility: its owner, notes and to-dos. Each form posts to its own handler,
// so a mistake in one form never blocks the others.
public class DetaljModel(FamilyDb db) : PageModel
{
    public Responsibility Item { get; private set; } = null!;
    public TodoItem NewTodo { get; } = new();
    public TodoItem? EditTodo { get; private set; } // after a refused edit: what was typed, under the to-do's Id
    public List<Completion> History { get; private set; } = [];
    public HashSet<int> Undoable { get; private set; } = []; // the history rows OnPostUndoAsync accepts

    public async Task<IActionResult> OnGetAsync(int id) => await LoadAsync(id) ? Page() : NotFound();

    public async Task<IActionResult> OnPostSaveAsync(int id, Responsibility item)
    {
        if (!ModelState.IsValid) return await LoadAsync(id) ? Page() : NotFound();
        var r = await db.Responsibilities.FindAsync(id);
        if (r is null) return NotFound();
        r.Name = item.Name.Trim();
        r.Owner = item.Owner;
        r.Rhythm = item.Rhythm;
        // A watcher is one of the parents, and only a shared responsibility has one.
        r.Watcher = item.Owner == Owner.Both && item.Watcher is Owner.Parent1 or Owner.Parent2 ? item.Watcher : Owner.Unassigned;
        r.Notes = item.Notes;
        r.Guide = item.Guide;
        await db.SaveChangesAsync();
        return RedirectToPage(new { id });
    }

    // returnUrl: Månadsmöte removes a responsibility that does not apply and stays on its own page.
    public async Task<IActionResult> OnPostDeleteAsync(int id, string? returnUrl)
    {
        var r = await db.Responsibilities.FindAsync(id);
        if (r is null) return NotFound();
        db.Responsibilities.Remove(r); // its to-dos and history go with it
        await db.SaveChangesAsync();
        return returnUrl is not null && Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToPage("Index");
    }

    public async Task<IActionResult> OnPostAddTodoAsync(int id, TodoItem newTodo)
    {
        if (newTodo.Repeat != Repeat.None && newTodo.Due is null)
            ModelState.AddModelError("NewTodo.Due", "Något som upprepas behöver ett datum.");
        if (!ModelState.IsValid) return await LoadAsync(id) ? Page() : NotFound();
        if (!await db.Responsibilities.AnyAsync(r => r.Id == id)) return NotFound();
        db.Todos.Add(new TodoItem { ResponsibilityId = id, Title = newTodo.Title.Trim(), Due = newTodo.Due, Repeat = newTodo.Repeat });
        await db.SaveChangesAsync();
        return RedirectToPage(new { id });
    }

    // One click on a "Vad ingår" line: a plain to-do without date or repeat; Ändra sets those afterwards.
    public async Task<IActionResult> OnPostAddLineAsync(int id, string? title)
    {
        title = title?.Trim();
        if (string.IsNullOrEmpty(title) || title.Length > 200) return BadRequest();
        if (!await db.Responsibilities.AnyAsync(r => r.Id == id)) return NotFound();
        // Already an open to-do (a double click, a second tab): the line says "tillagd" when the page reloads.
        if (!await db.Todos.AnyAsync(t => t.ResponsibilityId == id && !t.Done && t.Title == title))
        {
            db.Todos.Add(new TodoItem { ResponsibilityId = id, Title = title });
            await db.SaveChangesAsync();
        }
        return RedirectToPage(new { id });
    }

    // Same rules as adding. A refused edit comes back with that row's form open (EditTodo).
    public async Task<IActionResult> OnPostEditTodoAsync(int id, int todoId, TodoItem editTodo)
    {
        if (!await LoadAsync(id) || Item.Todos.FirstOrDefault(t => t.Id == todoId) is not { } t) return NotFound();
        if (editTodo.Repeat != Repeat.None && editTodo.Due is null)
            ModelState.AddModelError("EditTodo.Due", "Något som upprepas behöver ett datum.");
        if (!ModelState.IsValid)
        {
            editTodo.Id = todoId;
            EditTodo = editTodo;
            return Page();
        }
        (t.Title, t.Due, t.Repeat) = (editTodo.Title.Trim(), editTodo.Due, editTodo.Repeat);
        await db.SaveChangesAsync();
        return RedirectToPage(new { id });
    }

    // Done is logged for the history. A repeating to-do then moves to its next date; anything else toggles done.
    public async Task<IActionResult> OnPostDoneAsync(int id, int todoId, string? returnUrl)
    {
        var t = await db.Todos.Include(t => t.Responsibility).FirstOrDefaultAsync(t => t.Id == todoId && t.ResponsibilityId == id);
        if (t is null) return NotFound();
        var today = Schedule.Today;
        if (t.Done)
        {
            // Undo also removes its log entry, so the history only shows what was really done.
            t.Done = false;
            var last = await db.Completions.Where(c => c.TodoId == t.Id).OrderByDescending(c => c.Id).FirstOrDefaultAsync();
            if (last is not null) db.Completions.Remove(last);
        }
        else
        {
            db.Completions.Add(new Completion { ResponsibilityId = id, TodoId = t.Id, Title = t.Title, Due = t.Due, DoneOn = today, Who = t.Responsibility!.Owner });
            if (t.Repeat != Repeat.None && t.Due is DateOnly due) t.Due = Schedule.Next(due, t.Repeat, today);
            else t.Done = true;
        }
        await db.SaveChangesAsync();
        return returnUrl is not null && Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToPage(new { id });
    }

    // Takes back the latest tick of a to-do, repeating or not: the log entry goes and the to-do is as it was before.
    public async Task<IActionResult> OnPostUndoAsync(int id, int completionId)
    {
        var c = await db.Completions.FirstOrDefaultAsync(c => c.Id == completionId && c.ResponsibilityId == id);
        if (c?.TodoId is not int todoId) return NotFound();
        var t = await db.Todos.FindAsync(todoId);
        if (t is null || await db.Completions.AnyAsync(x => x.TodoId == todoId && x.Id > completionId)) return NotFound();
        // The tick either marked it done or moved it to its next date; c.Due is the date it had.
        if (t.Done) t.Done = false; else t.Due = c.Due;
        db.Completions.Remove(c);
        await db.SaveChangesAsync();
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostDeleteTodoAsync(int id, int todoId)
    {
        var t = await db.Todos.FirstOrDefaultAsync(t => t.Id == todoId && t.ResponsibilityId == id);
        if (t is null) return NotFound();
        db.Todos.Remove(t);
        await db.SaveChangesAsync();
        return RedirectToPage(new { id });
    }

    async Task<bool> LoadAsync(int id)
    {
        var item = await db.Responsibilities.Include(r => r.Area)
            .Include(r => r.Todos.OrderBy(t => t.Done).ThenBy(t => t.Due == null).ThenBy(t => t.Due))
            .FirstOrDefaultAsync(r => r.Id == id);
        if (item is null) return false;
        Item = item;
        History = await db.Completions.Where(c => c.ResponsibilityId == id)
            .OrderByDescending(c => c.DoneOn).ThenByDescending(c => c.Id).Take(20).ToListAsync();
        // The latest tick of each to-do that still exists (TodoId is cleared when a to-do is deleted).
        // shortcut: judged from the 20 rows shown, which is right while ticks are logged in date order; the handler checks for real.
        Undoable = History.Where(c => c.TodoId != null).GroupBy(c => c.TodoId).Select(g => g.Max(c => c.Id)).ToHashSet();
        return true;
    }
}
