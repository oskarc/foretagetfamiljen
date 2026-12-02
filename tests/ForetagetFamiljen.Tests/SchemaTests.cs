using ForetagetFamiljen.Data;
using ForetagetFamiljen.Pages;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ForetagetFamiljen.Tests;

public class SchemaTests
{
    // In memory, with the real migrations: the four seeded routines and the foreign keys the family's database has.
    static FamilyDb NewDb()
    {
        var db = new FamilyDb(new DbContextOptionsBuilder<FamilyDb>().UseSqlite("Data Source=:memory:").Options);
        db.Database.OpenConnection();
        db.Database.Migrate();
        return db;
    }

    [Fact]
    public async Task Add_saves_the_routine_with_its_name_trimmed()
    {
        using var db = NewDb();
        var page = new SchemaModel(db) { NewName = "  Läxläsning ", NewTime = new(18, 0), NewWeekdaysOnly = true };

        Assert.IsType<RedirectToPageResult>(await page.OnPostAddAsync());

        var r = db.Routines.AsNoTracking().Single(r => r.Id > 4);
        Assert.Equal(("Läxläsning", new TimeOnly(18, 0), true), (r.Name, r.Time, r.WeekdaysOnly));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    [InlineData("12345678901234567890123456789012345678901234567890123456789012345678901234567890123456789012345678901")] // 101
    public async Task Add_without_a_usable_name_shows_the_page_again_and_saves_nothing(string? name)
    {
        using var db = NewDb();
        var page = new SchemaModel(db) { NewName = name };

        Assert.IsType<PageResult>(await page.OnPostAddAsync());

        Assert.Single(page.ModelState[nameof(page.NewName)]!.Errors);
        Assert.Equal(4, page.Routines.Count); // the schedule is still there to show
        Assert.Equal(4, db.Routines.Count());
    }

    [Fact]
    public async Task Delete_removes_the_routine_and_its_slots_only()
    {
        using var db = NewDb();
        db.RoutineSlots.AddRange(
            new RoutineSlot { RoutineId = 3, Day = DayOfWeek.Monday, Who = Owner.Parent1 },
            new RoutineSlot { RoutineId = 3, Day = DayOfWeek.Sunday, Who = Owner.Parent2 },
            new RoutineSlot { RoutineId = 4, Day = DayOfWeek.Monday, Who = Owner.Both });
        db.SaveChanges();
        db.ChangeTracker.Clear(); // like a new request: the slots are in the database only

        Assert.IsType<RedirectToPageResult>(await new SchemaModel(db).OnPostDeleteAsync(3));

        Assert.Equal([1, 2, 4], db.Routines.AsNoTracking().Select(r => r.Id).OrderBy(id => id));
        Assert.Equal(4, Assert.Single(db.RoutineSlots.AsNoTracking()).RoutineId);
        Assert.IsType<NotFoundResult>(await new SchemaModel(db).OnPostDeleteAsync(3));
    }
}
