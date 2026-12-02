using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ForetagetFamiljen.Data;

public enum Owner { Unassigned, Parent1, Parent2, Both }

public enum Repeat { None, Weekly, Monthly, Quarterly, HalfYearly, Yearly }

// How often a responsibility needs attention; the balance between the parents is counted per rhythm.
public enum Rhythm { Daily, Weekly, Sometimes }

// What an area or a responsibility is about and what owning it means. Stored as columns on its owner's row.
[ComplexType]
public class Guide
{
    [StringLength(1000, ErrorMessage = "Högst {1} tecken.")]
    public string? Intro { get; set; }

    [StringLength(2000, ErrorMessage = "Högst {1} tecken.")]
    public string? Tasks { get; set; } // one item per line

    [StringLength(1000, ErrorMessage = "Högst {1} tecken.")]
    public string? Value { get; set; }

    [StringLength(1000, ErrorMessage = "Högst {1} tecken.")]
    public string? Ownership { get; set; }

    public bool IsEmpty => string.IsNullOrWhiteSpace(Intro) && string.IsNullOrWhiteSpace(Tasks)
        && string.IsNullOrWhiteSpace(Value) && string.IsNullOrWhiteSpace(Ownership);

    public string[] TaskLines => (Tasks ?? "").Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
}

public class Area
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int SortOrder { get; set; }
    public Guide Guide { get; set; } = new();
    public List<Responsibility> Responsibilities { get; set; } = [];
}

public class Responsibility
{
    public int Id { get; set; }
    public int AreaId { get; set; }
    public Area? Area { get; set; }

    [Required(ErrorMessage = "Ange ett namn."), StringLength(200, ErrorMessage = "Högst {1} tecken.")]
    public string Name { get; set; } = "";

    public Owner Owner { get; set; }
    public Rhythm Rhythm { get; set; } = Rhythm.Weekly;

    // When Owner is Both: the one parent who keeps an eye on it. Unassigned = nobody named.
    public Owner Watcher { get; set; }

    [StringLength(4000, ErrorMessage = "Högst {1} tecken.")]
    public string? Notes { get; set; }

    public Guide Guide { get; set; } = new();
    public List<TodoItem> Todos { get; set; } = [];
    public List<Completion> Completions { get; set; } = [];
}

public class TodoItem
{
    public int Id { get; set; }
    public int ResponsibilityId { get; set; }
    public Responsibility? Responsibility { get; set; }

    [Required(ErrorMessage = "Skriv vad som ska göras."), StringLength(200, ErrorMessage = "Högst {1} tecken.")]
    public string Title { get; set; } = "";

    public DateOnly? Due { get; set; }
    public Repeat Repeat { get; set; }
    public bool Done { get; set; }
}

// A to-do that was ticked off, kept so progress can be followed over time.
// Who is the responsibility's owner at that moment (there is no login to say who clicked).
public class Completion
{
    public int Id { get; set; }
    public int ResponsibilityId { get; set; }
    public Responsibility? Responsibility { get; set; }
    public int? TodoId { get; set; }
    public string Title { get; set; } = "";
    public DateOnly? Due { get; set; }
    public DateOnly DoneOn { get; set; }
    public Owner Who { get; set; }

    public bool OnTime => Due is null || DoneOn <= Due;
}

public class CalendarEvent
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ange en titel."), StringLength(200, ErrorMessage = "Högst {1} tecken.")]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "Ange ett datum.")]
    public DateOnly Date { get; set; }

    public TimeOnly? Start { get; set; }
    public TimeOnly? End { get; set; }
    public Owner Who { get; set; }
    public bool RepeatWeekly { get; set; }
    public bool RepeatYearly { get; set; } // a birthday or another day that comes back every year
    public bool Vab { get; set; } // a VAB day: a parent is home with a sick child

    [StringLength(2000, ErrorMessage = "Högst {1} tecken.")]
    public string? Notes { get; set; }
}

// A parent's display name; Id is Parent1 or Parent2.
public class Person
{
    public Owner Id { get; set; }
    public string Name { get; set; } = "";
}

// A daily routine such as lämning or nattning, with who does it on each weekday.
public class Routine
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public TimeOnly? Time { get; set; }
    public bool WeekdaysOnly { get; set; }
    public List<RoutineSlot> Slots { get; set; } = [];

    public bool RunsOn(DayOfWeek d) => !WeekdaysOnly || d is not (DayOfWeek.Saturday or DayOfWeek.Sunday);
    public Owner WhoOn(DayOfWeek d) => Slots.FirstOrDefault(s => s.Day == d)?.Who ?? Owner.Unassigned;
}

public class RoutineSlot
{
    public int RoutineId { get; set; }
    public DayOfWeek Day { get; set; }
    public Owner Who { get; set; }
}

// What the weekly meeting decided for one week, found by that week's Monday. Unassigned = not decided.
public class WeekPlan
{
    [Key]
    public DateOnly Monday { get; set; }

    // shortcut: the menu is free text, one line per day; give each day its own field when the overview should show today's dinner
    [StringLength(2000, ErrorMessage = "Högst {1} tecken.")]
    public string? Meals { get; set; }

    public Owner Shopper { get; set; } // does the week's shopping
    public Owner Weekend { get; set; } // suggests what to do at the weekend
}

public enum MeetingKind { Weekly, Monthly }

public enum Followed { Yes, Partly, No } // the look-back answer: did we do what we said?

public enum Feel { Good, Okay, Heavy } // how it feels right now, one answer per parent

// One weekly or monthly meeting, kept so the parents can read it later and follow how it goes over time.
public class Meeting
{
    public int Id { get; set; }
    public MeetingKind Kind { get; set; }
    public DateOnly HeldOn { get; set; } // the day it was started
    public bool Closed { get; set; } // ended with "Avsluta mötet"; an open one is continued
    public int Step { get; set; } // where an open meeting is: index into Meetings.Steps(Kind)
    public Followed? Followed { get; set; }
    public Feel? Feel1 { get; set; } // Parent1
    public Feel? Feel2 { get; set; } // Parent2

    // Numbers as they were when the meeting closed, so trends do not change when things are edited or removed later.
    public int DoneCount { get; set; } // to-dos ticked off in the window before the meeting
    public int LateCount { get; set; } // of those, done after their date
    public int OverdueCount { get; set; } // open and past their date when it closed
    public int Owned1 { get; set; } // responsibilities owned by Parent1 / Parent2 / Both / nobody
    public int Owned2 { get; set; }
    public int OwnedBoth { get; set; }
    public int Unowned { get; set; }

    public List<MeetingNote> Notes { get; set; } = [];
}

// What the parents wrote on one step of a meeting. Key: (MeetingId, Step).
public class MeetingNote
{
    public int MeetingId { get; set; }
    public string Step { get; set; } = ""; // the step's key, e.g. "tillbaka"

    [StringLength(2000, ErrorMessage = "Högst {1} tecken.")]
    public string Text { get; set; } = "";
}
