using ForetagetFamiljen.Data;

namespace ForetagetFamiljen.Tests;

public class ScheduleTests
{
    [Fact]
    public void Next_keeps_the_rhythm_and_lands_after_today()
    {
        // Däckbyte due 1 April, done late in May: next is next April, not May.
        Assert.Equal(new DateOnly(2027, 4, 1), Schedule.Next(new(2026, 4, 1), Repeat.Yearly, new(2026, 5, 10)));
        // A weekly chore three weeks overdue jumps to the first date after today.
        Assert.Equal(new DateOnly(2026, 12, 3), Schedule.Next(new(2026, 11, 12), Repeat.Weekly, new(2026, 12, 1)));
        // Done early: still moves one step forward.
        Assert.Equal(new DateOnly(2027, 3, 5), Schedule.Next(new(2026, 12, 5), Repeat.Quarterly, new(2026, 12, 1)));
    }

    [Fact]
    public void Weekly_event_repeats_on_its_weekday_from_its_start_date()
    {
        var swim = new CalendarEvent { Title = "Simning", Date = new(2026, 12, 1), RepeatWeekly = true }; // a Tuesday
        Assert.True(Schedule.OccursOn(swim, new(2026, 12, 1)));
        Assert.True(Schedule.OccursOn(swim, new(2026, 12, 8)));
        Assert.False(Schedule.OccursOn(swim, new(2026, 11, 24)));
        Assert.False(Schedule.OccursOn(swim, new(2026, 12, 9)));
        Assert.False(Schedule.OccursOn(new CalendarEvent { Date = new(2026, 12, 1) }, new(2026, 12, 8)));
    }

    [Fact]
    public void Yearly_event_comes_back_on_its_date_and_meetings_skip_the_weekly_repeats()
    {
        var birthday = new CalendarEvent { Title = "Födelsedag", Date = new(2024, 2, 29), RepeatYearly = true };
        Assert.True(Schedule.OccursOn(birthday, new(2028, 2, 29)));
        Assert.True(Schedule.OccursOn(birthday, new(2027, 2, 28))); // no 29th that year
        Assert.False(Schedule.OccursOn(birthday, new(2028, 2, 28)));
        Assert.False(Schedule.OccursOn(birthday, new(2023, 2, 28)));
        // Saved with the year it began, the calendar opens on the next time it comes.
        Assert.Equal(new DateOnly(2027, 2, 28), Schedule.NextOn(birthday, new(2026, 12, 1)));
        Assert.Equal(new DateOnly(2028, 2, 29), Schedule.NextOn(birthday, new(2028, 2, 29)));

        // A weekly event shows only on the day it starts (a Wednesday), not on 3 and 10 March.
        var swim = new CalendarEvent { Title = "Simning", Date = new(2027, 2, 24), RepeatWeekly = true };
        var days = Schedule.Special([birthday, swim], new(2027, 2, 20), new(2027, 3, 10)).Select(x => (x.Day, x.Event.Title));
        Assert.Equal([(new DateOnly(2027, 2, 24), "Simning"), (new DateOnly(2027, 2, 28), "Födelsedag")], days);
    }

    [Fact]
    public void Week_starts_on_monday()
    {
        Assert.Equal(new DateOnly(2026, 11, 30), Schedule.MondayOf(new(2026, 12, 6)));
        Assert.Equal(new DateOnly(2026, 11, 30), Schedule.MondayOf(new(2026, 11, 30)));
    }

    [Fact]
    public void Seed_list_has_every_area_and_responsibility()
    {
        var areas = Seed.Areas();
        Assert.Equal(13, areas.Count);
        Assert.Equal(89, areas.Sum(a => a.Responsibilities.Count));
        Assert.Equal("Barnens kläder och utrustning", areas[0].Name);
        Assert.Equal("Rensa, sälja och skänka urvuxet", areas[0].Responsibilities[^1].Name);
        Assert.Equal("Övriga familjeprojekt", areas[^1].Responsibilities[^1].Name);
    }

    [Fact]
    public void Every_seeded_area_and_responsibility_has_a_guide()
    {
        var guides = Seed.Guides().ToDictionary(g => g.Name);
        foreach (var a in Seed.Areas())
        {
            Assert.True(guides.TryGetValue(a.Name, out var g), a.Name);
            Assert.False(string.IsNullOrWhiteSpace(g!.Intro), a.Name);
            var rs = (g.Responsibilities ?? []).ToDictionary(r => r.Name);
            foreach (var r in a.Responsibilities)
                Assert.True(rs.TryGetValue(r.Name, out var rg) && !string.IsNullOrWhiteSpace(rg.Intro), r.Name);
        }
    }
}
