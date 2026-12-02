using ForetagetFamiljen.Data;
using ForetagetFamiljen.Pages;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ForetagetFamiljen.Tests;

public class VeckomoteTests
{
    // An in-memory database lives as long as its connection is open; the context closes it when disposed.
    static FamilyDb NewDb()
    {
        var db = new FamilyDb(new DbContextOptionsBuilder<FamilyDb>().UseSqlite("Data Source=:memory:").Options);
        db.Database.OpenConnection();
        db.Database.Migrate();
        return db;
    }

    static int Step(string key) => Array.FindIndex(Meetings.Steps(MeetingKind.Weekly), s => s.Key == key);

    [Fact]
    public async Task Plan_is_saved_for_the_week_of_the_nearest_monday_and_last_weeks_plan_is_kept_for_the_look_back()
    {
        // Thursday still plans the week that is running, Friday to Sunday the next one. 7 December 2026 is a Monday.
        Assert.Equal(new DateOnly(2026, 11, 30), Schedule.PlanWeek(new(2026, 12, 3)));
        Assert.Equal(new DateOnly(2026, 12, 7), Schedule.PlanWeek(new(2026, 12, 4)));
        Assert.Equal(new DateOnly(2026, 12, 7), Schedule.PlanWeek(new(2026, 12, 6)));
        Assert.Equal(new DateOnly(2026, 12, 7), Schedule.PlanWeek(new(2026, 12, 7)));

        using var db = NewDb();
        // A meeting started a week ago and finished today still plans the week it was started for.
        var held = Schedule.Today.AddDays(-7);
        var monday = Schedule.PlanWeek(held);
        int plan = Step("plan"), next = plan + 1;
        db.WeekPlans.Add(new WeekPlan { Monday = monday.AddDays(-7), Meals = "Förra veckans mat" });
        db.Meetings.Add(new Meeting { Kind = MeetingKind.Weekly, HeldOn = held, Step = plan });
        db.SaveChanges();

        // Passing the plan step with nothing filled in saves no plan, so the week still reads as not planned.
        await new VeckomoteModel(db).OnPostGoAsync(plan, plan);
        Assert.Single(db.WeekPlans);

        await new VeckomoteModel(db) { Plan = new() { Meals = " Soppa ", Shopper = Owner.Parent1 } }.OnPostGoAsync(plan, plan);
        await new VeckomoteModel(db) { Plan = new() { Meals = "Måndag: soppa", Shopper = Owner.Parent2, Weekend = Owner.Both } }.OnPostGoAsync(plan, next);
        // The form of another step has no plan fields: its empty plan leaves the saved one alone.
        await new VeckomoteModel(db).OnPostGoAsync(next, plan);

        var page = new VeckomoteModel(db);
        await page.OnGetAsync();
        Assert.Equal("plan", page.Current.Key);
        Assert.Equal(2, db.WeekPlans.Count());
        Assert.Equal((monday, "Måndag: soppa", Owner.Parent2, Owner.Both), (page.Plan.Monday, page.Plan.Meals, page.Plan.Shopper, page.Plan.Weekend));
        Assert.Equal("Förra veckans mat", page.LastPlan!.Meals);
    }

    [Fact]
    public async Task A_refused_step_saves_nothing_and_shows_the_same_step_again()
    {
        using var db = NewDb();
        int tillbaka = Step("tillbaka");
        db.Meetings.Add(new Meeting { Kind = MeetingKind.Weekly, HeldOn = Schedule.Today, Step = tillbaka });
        db.SaveChanges();

        var page = new VeckomoteModel(db) { Note = "för lång", Followed = Followed.Yes };
        page.ModelState.AddModelError(nameof(page.Note), "Högst 2000 tecken.");
        Assert.IsType<PageResult>(await page.OnPostGoAsync(tillbaka, tillbaka + 1));
        Assert.Equal("tillbaka", page.Current.Key);

        db.ChangeTracker.Clear();
        var saved = db.Meetings.Include(m => m.Notes).Single();
        Assert.Equal(tillbaka, saved.Step);
        Assert.Null(saved.Followed);
        Assert.Empty(saved.Notes);
    }

    [Fact]
    public async Task Each_answer_is_saved_on_its_own_step_and_closing_stores_the_meeting()
    {
        using var db = NewDb();
        int tillbaka = Step("tillbaka"), avslut = Step("avslut");
        db.Meetings.Add(new Meeting { Kind = MeetingKind.Weekly, HeldOn = Schedule.Today });
        db.SaveChanges();

        // The first step does not hold the question, so an answer sent with it is not saved.
        await new VeckomoteModel(db) { Note = "Hämtningarna", Followed = Followed.No }.OnPostGoAsync(0, tillbaka);
        Assert.Null(db.Meetings.Single().Followed);
        await new VeckomoteModel(db) { Note = "Tisdagen sprack", Followed = Followed.Partly }.OnPostGoAsync(tillbaka, avslut);
        var result = await new VeckomoteModel(db) { Feel1 = Feel.Good, Feel2 = Feel.Heavy }.OnPostCloseAsync(avslut);

        db.ChangeTracker.Clear();
        var saved = db.Meetings.Include(m => m.Notes).Single();
        Assert.Equal(saved.Id, Assert.IsType<RedirectToPageResult>(result).RouteValues!["sparat"]);
        Assert.True(saved.Closed);
        Assert.Equal((Followed.Partly, Feel.Good, Feel.Heavy), (saved.Followed, saved.Feel1, saved.Feel2));
        Assert.Equal(["tack", "tillbaka"], saved.Notes.Select(n => n.Step).Order());

        // Closed: the page is back on its start screen, with the meeting among the latest.
        var page = new VeckomoteModel(db);
        await page.OnGetAsync();
        Assert.Null(page.Meeting);
        Assert.Equal(saved.Id, Assert.Single(page.Recent).Id);
    }
}
