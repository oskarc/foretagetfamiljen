namespace ForetagetFamiljen.Data;

// What the stored meetings say over time, for the Möten page. Worked out from what is loaded, so it is tested without a page.
public class MeetingTrends
{
    public const int Weeks = 12;
    public const int SplitShown = 6;

    // The weeks shown, by their Monday, oldest first: the last twelve, or fewer when the first meeting was saved later,
    // so the weeks before the family started never show as missed. They end with this week once its weekly meeting is held
    // (or the first meeting is this week), otherwise with last week, so a week that is still running never shows as missed.
    public List<(DateOnly Monday, bool Held)> WeeksHeld { get; }
    public DateOnly Since => WeeksHeld[0].Monday;

    public string HeldSentence => WeeksHeld.Count == Weeks
        ? $"Veckomöte {WeeksHeld.Count(w => w.Held)} av de senaste {Weeks} veckorna."
        : $"Veckomöte {WeeksHeld.Count(w => w.Held)} av {WeeksHeld.Count} {(WeeksHeld.Count == 1 ? "vecka" : "veckor")} sedan ni började spara möten.";

    // The closed meetings of both kinds from Since, oldest first. Every block reads these.
    public List<Meeting> Meetings { get; }
    public List<Meeting> Weekly => Meetings.Where(m => m.Kind == MeetingKind.Weekly).ToList();
    public List<Meeting> Split => Meetings.TakeLast(SplitShown).ToList();

    // Who was named in the week plans from Since; nobody named is left out.
    public Dictionary<Owner, int> Shoppers { get; }
    public Dictionary<Owner, int> Weekends { get; }

    // meetings: every stored meeting, so the first one is known.
    public MeetingTrends(IEnumerable<Meeting> meetings, IEnumerable<WeekPlan> plans, DateOnly today)
    {
        var closed = meetings.Where(m => m.Closed).ToList();
        var held = closed.Where(m => m.Kind == MeetingKind.Weekly).Select(m => Schedule.MondayOf(m.HeldOn)).ToHashSet();
        var first = closed.Count == 0 ? DateOnly.MinValue : Schedule.MondayOf(closed.Min(m => m.HeldOn));
        var thisWeek = Schedule.MondayOf(today);
        var last = held.Contains(thisWeek) || first == thisWeek ? thisWeek : thisWeek.AddDays(-7);
        WeeksHeld = Enumerable.Range(1 - Weeks, Weeks).Select(i => last.AddDays(7 * i)).Where(d => d >= first)
            .Select(d => (d, held.Contains(d))).ToList();
        Meetings = closed.Where(m => m.HeldOn >= Since).OrderBy(m => m.HeldOn).ThenBy(m => m.Id).ToList();
        var shown = plans.Where(p => p.Monday >= Since).ToList();
        Shoppers = Named(shown.Select(p => p.Shopper));
        Weekends = Named(shown.Select(p => p.Weekend));
    }

    static Dictionary<Owner, int> Named(IEnumerable<Owner> who) =>
        who.Where(o => o != Owner.Unassigned).GroupBy(o => o).ToDictionary(g => g.Key, g => g.Count());

    // The split as it was stored when the meeting closed, in the shape _Stack takes.
    public static Dictionary<Owner, int> Owned(Meeting m) => new()
    {
        [Owner.Parent1] = m.Owned1,
        [Owner.Parent2] = m.Owned2,
        [Owner.Both] = m.OwnedBoth,
        [Owner.Unassigned] = m.Unowned,
    };

    // Every answer with its count, in the order of the enum: "ja 5, delvis 3, nej 1".
    public static string Tally<T>(IEnumerable<T> answers, Func<T, string> label) where T : struct, Enum
    {
        var all = answers.ToList();
        return string.Join(", ", Enum.GetValues<T>().Select(v => $"{label(v).ToLower()} {all.Count(a => a.Equals(v))}"));
    }

    // How a number moved from the first meeting shown to the last.
    public static string Change(int first, int last) => first == last ? $"är kvar på {last}" : $"har gått från {first} till {last}";

    public string SplitSentence => Split is [var only]
        ? $"Ej fördelat var {only.Unowned} när mötet avslutades."
        : $"Ej fördelat {Change(Split[0].Unowned, Split[^1].Unowned)} sedan {Split[0].HeldOn:d MMMM}.";

    public string DoneSentence => Weekly is [var only]
        ? $"Vid mötet var {only.DoneCount} avbockade, {only.LateCount} av dem sent, och {only.OverdueCount} försenade."
        : $"Avbockat per vecka {Change(Weekly[0].DoneCount, Weekly[^1].DoneCount)}, och försenat vid mötet {Change(Weekly[0].OverdueCount, Weekly[^1].OverdueCount)}.";

    public static string Ago(DateOnly day, DateOnly today) => (today.DayNumber - day.DayNumber) switch
    {
        0 => "idag",
        1 => "igår",
        var n => $"{n} dagar sedan",
    };
}
