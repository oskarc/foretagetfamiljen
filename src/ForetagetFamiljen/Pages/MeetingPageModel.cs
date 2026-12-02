using System.ComponentModel.DataAnnotations;
using ForetagetFamiljen.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ForetagetFamiljen.Pages;

// What the weekly and the monthly meeting page share: a stored meeting that is walked through one step at a time.
// The step shown comes from Meeting.Step, never from the URL, so ticking a to-do (which returns to the page's path)
// and coming back through the menu both land on the step the parents were on.
public abstract class MeetingPageModel(FamilyDb db, MeetingKind kind) : PageModel
{
    // The id of the step form. The buttons in _MeetingSteps sit outside the form and submit it through this id.
    public const string FormId = "steg";

    protected FamilyDb Db => db;

    public DateOnly Today { get; } = Schedule.Today;
    public MeetingKind Kind => kind;
    public MeetingStep[] Steps { get; } = Meetings.Steps(kind);
    public Meeting? Meeting { get; private set; } // the open one; without it the page shows the start screen
    public List<Meeting> Recent { get; private set; } = []; // the last closed ones, newest first, with their notes

    // Clamped, so an open meeting still shows after a step was taken out of the list.
    public int StepIndex => Math.Clamp(Meeting!.Step, 0, Steps.Length - 1);
    public MeetingStep Current => Steps[StepIndex];

    // The fields of the step form. Followed is on the step "tillbaka", Feel1 and Feel2 on "avslut".
    // shortcut: ticking a to-do reloads the page, so a note typed but not yet saved on that step is lost, save the note together with the tick if that bites
    [BindProperty, StringLength(2000, ErrorMessage = "Högst {1} tecken.")]
    public string? Note { get; set; }

    [BindProperty]
    public Followed? Followed { get; set; }

    [BindProperty]
    public Feel? Feel1 { get; set; }

    [BindProperty]
    public Feel? Feel2 { get; set; }

    // The page's own data for the step shown.
    protected abstract Task LoadAsync(Meeting meeting);

    // The page's own fields on the step being saved (Current), e.g. the week plan. The base saves the changes.
    protected virtual Task SaveStepAsync(Meeting meeting) => Task.CompletedTask;

    public async Task OnGetAsync() => await ShowAsync(await Meetings.OpenAsync(db, kind));

    public async Task<IActionResult> OnPostStartAsync()
    {
        await Meetings.StartAsync(db, kind, Today);
        return RedirectToPage();
    }

    // step: the step the form was shown for. go: the step to show next.
    public Task<IActionResult> OnPostGoAsync(int step, int go) => SaveAsync(step, go);

    public Task<IActionResult> OnPostCloseAsync(int step) => SaveAsync(step, null);

    // For a meeting started by mistake.
    public async Task<IActionResult> OnPostCancelAsync()
    {
        if (await Meetings.OpenAsync(db, kind) is { } meeting)
        {
            db.Meetings.Remove(meeting); // its notes go with it
            await db.SaveChangesAsync();
        }
        return RedirectToPage();
    }

    // Fills the page from what is saved.
    async Task ShowAsync(Meeting? meeting)
    {
        Meeting = meeting;
        Recent = await db.Meetings.Include(m => m.Notes).Where(m => m.Kind == kind && m.Closed)
            .OrderByDescending(m => m.HeldOn).ThenByDescending(m => m.Id).Take(3).ToListAsync();
        if (meeting is null) return;
        Note = meeting.Notes.FirstOrDefault(n => n.Step == Current.Key)?.Text;
        (Followed, Feel1, Feel2) = (meeting.Followed, meeting.Feel1, meeting.Feel2);
        await LoadAsync(meeting);
    }

    // Saves what the step form holds, then moves to step `go`, or closes the meeting when there is none.
    async Task<IActionResult> SaveAsync(int step, int? go)
    {
        if (await Meetings.OpenAsync(db, kind) is not { } meeting) return RedirectToPage(); // closed or cancelled in another tab
        // The form says which step it holds. A page left open on an earlier step (the browser's back button,
        // a second device) then saves that step, and never writes its fields over the step the meeting has moved to.
        meeting.Step = Math.Clamp(step, 0, Steps.Length - 1);
        if (!ModelState.IsValid)
        {
            // The same step again, nothing saved. Its fields still show what was typed: the tag helpers read ModelState first.
            await ShowAsync(meeting);
            return Page();
        }
        Meeting = meeting;
        var key = Current.Key;
        if (key == "tillbaka") meeting.Followed = Followed;
        if (key == "avslut") (meeting.Feel1, meeting.Feel2) = (Feel1, Feel2);
        await SaveStepAsync(meeting);
        if (go is int next) meeting.Step = Math.Clamp(next, 0, Steps.Length - 1);
        await Meetings.SaveNoteAsync(db, meeting, key, Note);
        if (go is not null) return RedirectToPage();

        await Meetings.CloseAsync(db, meeting, Today);
        return RedirectToPage(new { sparat = meeting.Id });
    }
}
