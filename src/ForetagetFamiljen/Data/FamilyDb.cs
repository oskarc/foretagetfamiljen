using Microsoft.EntityFrameworkCore;

namespace ForetagetFamiljen.Data;

public class FamilyDb(DbContextOptions<FamilyDb> options) : DbContext(options)
{
    public DbSet<Area> Areas => Set<Area>();
    public DbSet<Responsibility> Responsibilities => Set<Responsibility>();
    public DbSet<TodoItem> Todos => Set<TodoItem>();
    public DbSet<Completion> Completions => Set<Completion>();
    public DbSet<CalendarEvent> Events => Set<CalendarEvent>();
    public DbSet<Person> People => Set<Person>();
    public DbSet<Routine> Routines => Set<Routine>();
    public DbSet<RoutineSlot> RoutineSlots => Set<RoutineSlot>();
    public DbSet<WeekPlan> WeekPlans => Set<WeekPlan>();
    public DbSet<Meeting> Meetings => Set<Meeting>();
    public DbSet<MeetingNote> MeetingNotes => Set<MeetingNote>();

    // Enums are saved as text, so reordering them in code never changes saved data.
    protected override void ConfigureConventions(ModelConfigurationBuilder b)
    {
        b.Properties<Owner>().HaveConversion<string>();
        b.Properties<Repeat>().HaveConversion<string>();
        b.Properties<Rhythm>().HaveConversion<string>();
        b.Properties<MeetingKind>().HaveConversion<string>();
        b.Properties<Followed>().HaveConversion<string>();
        b.Properties<Feel>().HaveConversion<string>();
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Person>().HasData(
            new Person { Id = Owner.Parent1, Name = "Förälder 1" },
            new Person { Id = Owner.Parent2, Name = "Förälder 2" });

        b.Entity<RoutineSlot>().HasKey(s => new { s.RoutineId, s.Day });
        b.Entity<Routine>().HasData(
            new Routine { Id = 1, Name = "Lämning på förskolan", Time = new(8, 0), WeekdaysOnly = true },
            new Routine { Id = 2, Name = "Hämtning på förskolan", Time = new(16, 0), WeekdaysOnly = true },
            new Routine { Id = 3, Name = "Middag", Time = new(17, 30) },
            new Routine { Id = 4, Name = "Nattning", Time = new(19, 0) });

        // One note per step of a meeting. Deleting the meeting removes its notes.
        b.Entity<MeetingNote>().HasKey(n => new { n.MeetingId, n.Step });

        // Deleting a to-do keeps its history; deleting the responsibility removes both.
        b.Entity<Completion>().HasOne<TodoItem>().WithMany().HasForeignKey(c => c.TodoId).OnDelete(DeleteBehavior.SetNull);
    }

    // One-off events inside the range, plus repeating events that started before it ends; Schedule.On picks their days.
    public IQueryable<CalendarEvent> EventsBetween(DateOnly from, DateOnly to) =>
        Events.Where(e => e.Date <= to && (e.Date >= from || e.RepeatWeekly || e.RepeatYearly));

    // Open dated to-dos that can show up on or before `to`.
    public IQueryable<TodoItem> OpenTodosUntil(DateOnly to) =>
        Todos.Include(t => t.Responsibility).Where(t => !t.Done && t.Due != null && t.Due <= to);

    // Sets the plan for the week that starts on that Monday; the caller saves. Earlier weeks stay as they were.
    public async Task SetWeekPlanAsync(DateOnly monday, WeekPlan plan)
    {
        var row = await WeekPlans.FindAsync(monday);
        // Nothing filled in and nothing saved before: no row, so the week still reads as not planned.
        if (row is null && string.IsNullOrWhiteSpace(plan.Meals) && plan.Shopper == Owner.Unassigned && plan.Weekend == Owner.Unassigned) return;
        if (row is null) WeekPlans.Add(row = new WeekPlan { Monday = monday });
        (row.Meals, row.Shopper, row.Weekend) = (plan.Meals?.Trim(), plan.Shopper, plan.Weekend);
    }

    public IQueryable<Routine> RoutinesInOrder() =>
        Routines.Include(r => r.Slots).OrderBy(r => r.Time == null).ThenBy(r => r.Time).ThenBy(r => r.Id);

    public Task<Dictionary<Owner, int>> OwnerCountsAsync() =>
        Responsibilities.GroupBy(r => r.Owner)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);

    // Like OwnerCountsAsync, but split by rhythm, so it shows who has the daily ones. Grouped in memory: two levels.
    public async Task<Dictionary<Rhythm, Dictionary<Owner, int>>> OwnerCountsByRhythmAsync() =>
        (await Responsibilities.Select(r => new { r.Owner, r.Rhythm }).ToListAsync())
            .GroupBy(r => r.Rhythm).ToDictionary(g => g.Key, g => g.GroupBy(r => r.Owner).ToDictionary(o => o.Key, o => o.Count()));
}
