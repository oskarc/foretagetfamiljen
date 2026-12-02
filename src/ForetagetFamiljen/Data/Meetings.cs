using Microsoft.EntityFrameworkCore;

namespace ForetagetFamiljen.Data;

// One step of a meeting. About is the line the agenda shows before the meeting starts.
public record MeetingStep(string Key, string Title, string About);

// What the weekly and the monthly meeting share: their steps, and starting, noting and closing a stored meeting.
public static class Meetings
{
    // The agenda in the order it is walked through; move a line to change the order.
    // Notes are saved under the key, so a key stays the same once meetings have been held.
    public static MeetingStep[] Steps(MeetingKind kind) => kind == MeetingKind.Weekly
        ?
        [
            new("tack", "Tack", "Säg var sin sak ni uppskattade i veckan."),
            new("tillbaka", "Tillbakablick", "Gjorde vi som vi sa?"),
            new("vecka", "Kommande vecka", "Gå igenom veckan dag för dag."),
            new("tid", "Tid", "Får båda egen tid, och blir det tid för er två?"),
            new("plan", "Veckans plan", "Mat, veckohandling och helgen."),
            new("darpa", "Veckan därpå", "Behöver något förberedas redan nu?"),
            new("avslut", "Avslut", "Vad tar var och en med sig?"),
        ]
        :
        [
            new("tack", "Tack", "Säg var sin sak ni uppskattade den här månaden."),
            new("tillbaka", "Tillbakablick", "Gjorde vi som vi sa?"),
            new("manad", "Månaden framåt", "Vad behöver bokas, köpas eller förberedas?"),
            new("gora", "Att göra", "Det som har datum den närmaste tiden."),
            new("fordelning", "Fördelning", "Hur ansvaret är fördelat mellan er."),
            new("avslut", "Avslut", "Vad tar var och en med sig?"),
        ];

    public static string Label(this MeetingKind k) => k == MeetingKind.Weekly ? "Veckomöte" : "Månadsmöte";

    public static string Label(this Followed f) => f switch
    {
        Followed.Yes => "Ja",
        Followed.Partly => "Delvis",
        _ => "Nej",
    };

    public static string Label(this Feel f) => f switch
    {
        Feel.Good => "Bra",
        Feel.Okay => "Okej",
        _ => "Tungt",
    };

    // The meeting of that kind that is started but not closed, with its notes.
    public static Task<Meeting?> OpenAsync(FamilyDb db, MeetingKind kind) =>
        db.Meetings.Include(m => m.Notes).OrderBy(m => m.Id).FirstOrDefaultAsync(m => m.Kind == kind && !m.Closed);

    // Continues the open meeting when there is one, so there is one open meeting per kind.
    // shortcut: two starts in the same moment (two devices) give two open meetings and the second turns up when the first is closed, add a unique index on the open meeting per kind if that happens
    public static async Task<Meeting> StartAsync(FamilyDb db, MeetingKind kind, DateOnly today)
    {
        if (await OpenAsync(db, kind) is { } open) return open;
        var meeting = new Meeting { Kind = kind, HeldOn = today };
        db.Meetings.Add(meeting);
        await db.SaveChangesAsync();
        return meeting;
    }

    // One note per step. An empty one removes the row, so a saved meeting only shows the steps where something was written.
    // The meeting comes from OpenAsync or StartAsync, with its notes loaded.
    public static async Task SaveNoteAsync(FamilyDb db, Meeting meeting, string step, string? text)
    {
        var note = meeting.Notes.FirstOrDefault(n => n.Step == step);
        if (string.IsNullOrWhiteSpace(text))
        {
            if (note is not null) db.Remove(note);
        }
        else if (note is null) meeting.Notes.Add(new MeetingNote { Step = step, Text = text.Trim() });
        else note.Text = text.Trim();
        await db.SaveChangesAsync();
    }

    // Closes the meeting and stores the numbers as they are now. The window for what was ticked off is the time since the last meeting should have been.
    public static async Task CloseAsync(FamilyDb db, Meeting meeting, DateOnly today)
    {
        var since = today.AddDays(meeting.Kind == MeetingKind.Weekly ? -7 : -30);
        var done = await db.Completions.Where(c => c.DoneOn > since).ToListAsync();
        var owners = await db.OwnerCountsAsync();

        meeting.Closed = true;
        meeting.DoneCount = done.Count;
        meeting.LateCount = done.Count(c => !c.OnTime);
        meeting.OverdueCount = await db.Todos.CountAsync(t => !t.Done && t.Due < today);
        meeting.Owned1 = owners.GetValueOrDefault(Owner.Parent1);
        meeting.Owned2 = owners.GetValueOrDefault(Owner.Parent2);
        meeting.OwnedBoth = owners.GetValueOrDefault(Owner.Both);
        meeting.Unowned = owners.GetValueOrDefault(Owner.Unassigned);
        await db.SaveChangesAsync();
    }
}
