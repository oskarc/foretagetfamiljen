namespace ForetagetFamiljen.Data;

// Things that come back every year and are easy to forget. Each belongs to a seeded responsibility, found by its name.
public static class Arshjul
{
    // Date is the day of the year it falls on; null = no fixed day.
    public record Item((int Month, int Day)? Date, string Title, string Responsibility, string Note);

    public static readonly Item[] Items =
    [
        new((12, 1), "Byta till vinterdäck", "Däckbyte och däckinköp", "Vinterdäck krävs 1 december–31 mars när det är vinterväglag."),
        new((4, 15), "Byta till sommardäck", "Däckbyte och däckinköp", "Dubbdäck får användas 1 oktober–15 april, längre bara om det är eller väntas bli vinterväglag."),
        new((5, 2), "Lämna deklarationen", "Deklaration och ROT-avdrag", "Sista dag är oftast i början av maj (4 maj 2026). Kontrollera årets datum hos Skatteverket."),
        new((12, 1), "Testa brandvarnarna", "Underhåll och reparationer", "1 december är Brandvarnardagen."),
        new((9, 25), "Gå igenom hemberedskapen", "Hemberedskap", "Beredskapsveckan infaller vecka 39, i slutet av september."),
        new(null, "Kolla när bilen ska besiktas", "Service och besiktning", "Första besiktningen ska göras senast 36 månader efter att bilen togs i trafik, nästa inom 24 månader och sedan var 14:e månad."),
        new(null, "Kolla när nästa BVC-besök är", "Vårdbesök", "BVC kallar till besök vid omkring 2,5–3 år, 4 år och 5 år."),
        new(null, "Kolla hur många föräldradagar som är kvar", "Myndighetskontakter", "Högst 96 dagar med föräldrapenning kan sparas efter barnets fyraårsdag."),
    ];

    // The months (1-12) a to-do repeating within the year falls in, counted from the month it is due. Empty for other repeats.
    public static int[] Months(int dueMonth, Repeat repeat)
    {
        var step = repeat switch { Repeat.Yearly => 12, Repeat.HalfYearly => 6, Repeat.Quarterly => 3, _ => 0 };
        return step == 0 ? [] : Enumerable.Range(0, 12 / step).Select(k => (dueMonth - 1 + k * step) % 12 + 1).Order().ToArray();
    }

    // The next time a yearly day comes around: this year until it has passed, then next year.
    public static DateOnly Next((int Month, int Day) date, DateOnly today)
    {
        var d = new DateOnly(today.Year, date.Month, date.Day);
        return d < today ? d.AddYears(1) : d;
    }
}
