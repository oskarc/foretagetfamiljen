using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace ForetagetFamiljen.Data;

// The starting list of responsibilities, added once to an empty database.
public static class Seed
{
    const string List = """
        Barnens kläder och utrustning
        - Inventera kläder och storlekar
        - Köpa kläder
        - Köpa skor
        - Säsongsanpassa barnens garderob
        + Förskolans extrakläder
        - Märka kläder
        - Rensa, sälja och skänka urvuxet

        Förskola och skolstart
        + Läsa information från förskolan
        - Hålla koll på stängningsdagar
        - Anmäla ledighet och frånvaro
        - Utvecklingssamtal
        - Föräldramöten
        - Skolval och skolstart
        - Ansökan om fritids

        Barnens hälsa
        - Tandläkare
        - Vårdbesök
        - Vaccinationer
        - Mediciner och apoteksinköp
        - Samordna VAB

        Barnens fritid och sociala liv
        - Hitta och anmäla till aktiviteter
        - Utrustning till aktiviteter
        + Logistik kring aktiviteter
        + Ordna lekdejter
        - Kompisars barnkalas och presenter
        - Barnens egna födelsedagar

        Mat och hushåll
        + Veckans matplanering
        + Inventera kyl, frys och skafferi
        + Matinköp
        * Matlagning
        * Disk och köksordning
        - Hushållsartiklar
        - Hygienprodukter
        * Matlådor och matsäckar

        Hemmet
        + Städplanering
        + Dammsugning och golv
        + Städning av badrum
        + Dammning
        + Tvätt
        + Vika och lägga undan tvätt
        + Byta sängkläder och handdukar
        + Återvinning
        - Underhåll och reparationer
        - Möbler och förvaring
        - Kontakt med hantverkare
        - Rensa och organisera hemmet
        - Hemberedskap

        Bilen
        - Service och besiktning
        - Däckbyte och däckinköp
        - Bilförsäkring
        - Reparationer och underhåll
        + Tankning
        - Biltvätt och städning
        - Barnens bilstolar

        Ekonomi och administration
        - Hushållsbudget
        - Räkningar och gemensamma utgifter
        - Abonnemang
        - Försäkringar och försäkringsärenden
        - Bolån och ränteförhandlingar
        - Barnens sparande
        - Deklaration och ROT-avdrag
        - Myndighetskontakter

        Semester och resor
        - Hitta resmål och semesteralternativ
        - Boka boende och resor
        - Samordna semesterledighet
        - Barnens packning
        - Reseutrustning
        - Planera lov och sommarledighet

        Familjens sociala liv
        + Kontakt och planering med släkten
        - Bjuda hem vänner
        - Presenter och uppvaktningar
        - Julklappar
        - Planera jul och andra högtider
        + Planera familjeaktiviteter på helgerna

        Familjens vardagslogistik
        + Hålla familjekalendern uppdaterad
        + Samordna kommande vecka
        + Planera hämtningar och lämningar
        * Morgonrutiner med barnen
        * Kvällsrutiner med barnen
        + Planera bådas egentid
        + Ha framförhållning inför kommande veckor

        Parrelationen
        + Ta initiativ till gemensam tid
        - Ordna barnvakt
        - Planera gemensamma aktiviteter
        - Ta initiativ till samtal om relationen

        Tillfälliga projekt
        - Renovering och kontakt med entreprenörer
        - Inredningsprojekt
        - Större inköp
        - Försäljning av saker
        - Övriga familjeprojekt
        """;

    // A line starting with "* " (daily), "+ " (weekly) or "- " (sometimes) is a responsibility in the area above it.
    public static List<Area> Areas()
    {
        var areas = new List<Area>();
        foreach (var line in List.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            Rhythm? rhythm = line[..2] switch { "* " => Rhythm.Daily, "+ " => Rhythm.Weekly, "- " => Rhythm.Sometimes, _ => null };
            if (rhythm is { } r) areas[^1].Responsibilities.Add(new Responsibility { Name = line[2..], Rhythm = r });
            else areas.Add(new Area { Name = line, SortOrder = areas.Count });
        }
        return areas;
    }

    // Texts for each area and responsibility: Data/Guide/NN.json, embedded in the app.
    public record GuideText(string Name, string Intro, string[] Tasks, string Value, string Ownership, GuideText[]? Responsibilities)
    {
        public Guide ToGuide() => new() { Intro = Intro, Tasks = string.Join('\n', Tasks), Value = Value, Ownership = Ownership };
    }

    public static List<GuideText> Guides()
    {
        var asm = typeof(Seed).Assembly;
        return asm.GetManifestResourceNames().Where(n => n.Contains(".Data.Guide.")).Order()
            .Select(n =>
            {
                using var s = asm.GetManifestResourceStream(n)!;
                return JsonSerializer.Deserialize<GuideText>(s, JsonSerializerOptions.Web)!;
            }).ToList();
    }

    public static void Run(FamilyDb db)
    {
        if (!db.Areas.Any())
        {
            db.Areas.AddRange(Areas());
            db.SaveChanges();
        }

        // Guide texts came after v1: fill them in once, and only where nothing is written yet, so edits are never overwritten.
        if (db.Areas.Any(a => a.Guide.Intro != null)) return;
        var areas = db.Areas.Include(a => a.Responsibilities).ToList();
        foreach (var g in Guides())
        {
            foreach (var area in areas.Where(a => a.Name == g.Name))
            {
                area.Guide = g.ToGuide();
                foreach (var rg in g.Responsibilities ?? [])
                    foreach (var r in area.Responsibilities.Where(r => r.Name == rg.Name && r.Guide.IsEmpty))
                        r.Guide = rg.ToGuide();
            }
        }
        db.SaveChanges();
    }

    // "Veckoschema" became "Rutiner". Applied in this order, longer phrases first; the Guide JSON files already use the result.
    public static readonly (string From, string To)[] Renames =
    [
        ("I appens veckoschema ser ni", "På sidan Rutiner ser ni"),
        ("Appens veckoschema visar", "Sidan Rutiner visar"),
        ("veckoschemat i appen", "sidan Rutiner"),
        (" enligt veckoschemat", ""), // "Turas om med nattningen" says enough
        ("i veckoschemat", "på sidan Rutiner"),
        ("veckoschemat", "sidan Rutiner"),
        ("kan titta i schemat och veta", "kan titta där och veta"),
        ("Din partner tittar i schemat och vet", "Din partner tittar där och vet"),
    ];

    static string? Renamed(string? s) => s is null ? null : Renames.Aggregate(s, (t, r) => t.Replace(r.From, r.To));

    // Once per database (Program.cs runs it with the GuideLinesAsTodos migration), so to-dos the family deleted never come back.
    // The new name goes into the texts first, then each "Vad ingår" line becomes a to-do of its responsibility.
    // shortcut: Guide.Tasks stays in the database for responsibilities though it is no longer shown or edited there; clear it if it ever confuses.
    public static void TodosFromGuides(FamilyDb db)
    {
        var areas = db.Areas.Include(a => a.Responsibilities.OrderBy(r => r.Id)).ThenInclude(r => r.Todos).ToList();
        foreach (var g in areas.Select(a => a.Guide).Concat(areas.SelectMany(a => a.Responsibilities).Select(r => r.Guide)))
            (g.Intro, g.Tasks, g.Value, g.Ownership) = (Renamed(g.Intro), Renamed(g.Tasks), Renamed(g.Value), Renamed(g.Ownership));
        foreach (var r in areas.SelectMany(a => a.Responsibilities))
        {
            foreach (var t in r.Todos) t.Title = Renamed(t.Title)!;
            var titles = r.Todos.Select(t => t.Title).ToHashSet();
            foreach (var line in r.Guide.TaskLines)
            {
                var title = line.Length > 200 ? line[..200].TrimEnd() : line; // a to-do title holds 200 characters
                if (titles.Add(title)) db.Todos.Add(new TodoItem { ResponsibilityId = r.Id, Title = title });
            }
        }
        db.SaveChanges();
    }
}
