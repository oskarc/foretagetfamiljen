using ForetagetFamiljen.Data;
using ForetagetFamiljen.Pages;
using ForetagetFamiljen.Pages.Ansvar;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ForetagetFamiljen.Tests;

public class AnsvarTests
{
    // An in-memory database lives as long as its connection is open; the context closes it when disposed.
    static FamilyDb NewDb()
    {
        var db = new FamilyDb(new DbContextOptionsBuilder<FamilyDb>().UseSqlite("Data Source=:memory:").Options);
        db.Database.OpenConnection();
        db.Database.Migrate();
        return db;
    }

    [Fact]
    public async Task Undo_takes_back_the_latest_tick_of_a_repeating_todo_and_no_other()
    {
        using var db = NewDb();
        var todo = new TodoItem { Title = "Tvätta lakan", Due = new(2026, 11, 20), Repeat = Repeat.Weekly };
        var r = new Responsibility { Name = "Tvätt", Todos = [todo] };
        db.Areas.Add(new Area { Name = "Test", Responsibilities = [r] });
        db.SaveChanges();
        var page = new DetaljModel(db);

        await page.OnPostDoneAsync(r.Id, todo.Id, null);
        var afterFirst = todo.Due;
        await page.OnPostDoneAsync(r.Id, todo.Id, null);
        var ticks = db.Completions.OrderBy(c => c.Id).ToList();
        Assert.Equal(2, ticks.Count);
        Assert.True(todo.Due > afterFirst && !todo.Done);

        // Not the latest tick, or another responsibility's: refused, nothing changes.
        Assert.IsType<NotFoundResult>(await page.OnPostUndoAsync(r.Id, ticks[0].Id));
        Assert.IsType<NotFoundResult>(await page.OnPostUndoAsync(r.Id + 1, ticks[1].Id));
        Assert.Equal(2, db.Completions.Count());

        Assert.IsType<RedirectToPageResult>(await page.OnPostUndoAsync(r.Id, ticks[1].Id));
        Assert.Equal(afterFirst, todo.Due);
        Assert.Equal(ticks[0].Id, Assert.Single(db.Completions).Id);

        // Now the first tick is the latest and can go too.
        await page.OnPostUndoAsync(r.Id, ticks[0].Id);
        Assert.Equal(new DateOnly(2026, 11, 20), todo.Due);
        Assert.Empty(db.Completions);
    }

    [Fact]
    public async Task Edit_changes_a_todo_and_refuses_a_repeat_without_a_date_or_another_responsibilitys_todo()
    {
        using var db = NewDb();
        var todo = new TodoItem { Title = "Tvätta lakan" };
        var r = new Responsibility { Name = "Tvätt", Todos = [todo] };
        var other = new Responsibility { Name = "Städning" };
        db.Areas.Add(new Area { Name = "Test", Responsibilities = [r, other] });
        db.SaveChanges();
        var edited = ("Tvätta lakan och handdukar", (DateOnly?)new DateOnly(2026, 12, 6), Repeat.Weekly);

        Assert.IsType<RedirectToPageResult>(await new DetaljModel(db).OnPostEditTodoAsync(r.Id, todo.Id,
            new() { Title = " Tvätta lakan och handdukar ", Due = new(2026, 12, 6), Repeat = Repeat.Weekly }));
        Assert.Equal(edited, (todo.Title, todo.Due, todo.Repeat));

        // Refused: the page comes back for a repeat without a date, 404 for a to-do of another responsibility.
        Assert.IsType<PageResult>(await new DetaljModel(db).OnPostEditTodoAsync(r.Id, todo.Id, new() { Title = "Annat", Repeat = Repeat.Monthly }));
        Assert.IsType<NotFoundResult>(await new DetaljModel(db).OnPostEditTodoAsync(other.Id, todo.Id, new() { Title = "Annat" }));
        var saved = db.Todos.AsNoTracking().Single();
        Assert.Equal(edited, (saved.Title, saved.Due, saved.Repeat));
    }

    [Fact]
    public void Upgrade_renames_and_turns_each_guide_line_into_one_todo_in_order_once()
    {
        using var db = NewDb();
        var r = new Responsibility
        {
            Name = "Nattning",
            Guide = new() { Tasks = "Bada\nTuras om enligt veckoschemat\nSaga", Intro = "I appens veckoschema ser ni vem." },
            Todos = [new() { Title = "Bada", Done = true }],
        };
        db.Areas.Add(new Area { Name = "Test", Guide = new() { Ownership = "Fyll i veckoschemat i appen." }, Responsibilities = [r] });
        db.SaveChanges();

        Seed.TodosFromGuides(db);
        Seed.TodosFromGuides(db); // a second run adds nothing

        var titles = db.Todos.AsNoTracking().OrderBy(t => t.Id).Select(t => t.Title).ToList();
        Assert.Equal(["Bada", "Turas om", "Saga"], titles); // the done "Bada" is not added again
        var saved = db.Responsibilities.AsNoTracking().Single();
        Assert.Equal("På sidan Rutiner ser ni vem.", saved.Guide.Intro);
        Assert.Equal("Fyll i sidan Rutiner.", db.Areas.AsNoTracking().Single().Guide.Ownership);
    }

    [Fact]
    public void Arshjul_next_is_this_year_until_the_day_has_passed()
    {
        Assert.Equal(new DateOnly(2026, 12, 1), Arshjul.Next((12, 1), new(2026, 6, 10)));
        Assert.Equal(new DateOnly(2026, 12, 1), Arshjul.Next((12, 1), new(2026, 12, 1))); // the day itself has not passed
        Assert.Equal(new DateOnly(2027, 4, 15), Arshjul.Next((4, 15), new(2026, 12, 1)));
    }

    [Fact]
    public void Arshjul_items_point_at_seeded_responsibilities()
    {
        var names = Seed.Areas().SelectMany(a => a.Responsibilities).Select(r => r.Name).ToHashSet();
        Assert.All(Arshjul.Items, i => Assert.Contains(i.Responsibility, names));
    }

    [Fact]
    public async Task Arshjul_add_gives_one_todo_however_many_clicks()
    {
        using var db = NewDb();
        db.Areas.Add(new Area { Name = "Test", Responsibilities = [new() { Name = Arshjul.Items[0].Responsibility }] });
        db.SaveChanges();
        var page = new ArshjulModel(db);

        await page.OnPostAddAsync(0);
        await page.OnPostAddAsync(0);

        var t = Assert.Single(db.Todos);
        Assert.Equal((Arshjul.Items[0].Title, Repeat.Yearly, 12, 1), (t.Title, t.Repeat, t.Due!.Value.Month, t.Due.Value.Day));
    }
}
