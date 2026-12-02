using ForetagetFamiljen.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();

// The database lives outside the project folder, so a rebuild, a git clean or starting from another folder never loses it.
var dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ForetagetFamiljen");
Directory.CreateDirectory(dataDir);
builder.Services.AddDbContext<FamilyDb>(o => o.UseSqlite(
    builder.Configuration.GetConnectionString("Familj") ?? $"Data Source={Path.Combine(dataDir, "familjen.db")}"));
builder.Services.AddScoped<Family>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
    // Copy the database before its schema changes, so a failed upgrade never costs the family's data.
    var file = db.Database.GetDbConnection().DataSource;
    var pending = db.Database.GetPendingMigrations().ToList();
    if (pending.Count > 0 && File.Exists(file))
        db.Database.ExecuteSql($"VACUUM INTO {file + DateTime.Now.ToString(".yyyyMMdd-HHmmss") + ".bak"}");
    db.Database.Migrate();
    Seed.Run(db);
    // The empty migration marks that this database has had the upgrade, so it runs exactly once.
    if (pending.Any(m => m.EndsWith("_GuideLinesAsTodos"))) Seed.TodosFromGuides(db);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseRequestLocalization("sv-SE");

app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();
