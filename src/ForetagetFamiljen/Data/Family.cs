using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ForetagetFamiljen.Data;

// Names and colours for owners. Scoped per request, so the names are read at most once per page.
public class Family(FamilyDb db)
{
    Dictionary<Owner, string>? names;

    // The order owners are shown in bars and legends.
    public static readonly Owner[] Order = [Owner.Parent1, Owner.Parent2, Owner.Both, Owner.Unassigned];

    public string Name(Owner o) => o switch
    {
        Owner.Both => "Båda",
        Owner.Unassigned => "Ej fördelat",
        _ => (names ??= db.People.ToDictionary(p => p.Id, p => p.Name)).GetValueOrDefault(o) ?? o.ToString(),
    };

    public bool NamesAreDefault => Name(Owner.Parent1) == "Förälder 1" && Name(Owner.Parent2) == "Förälder 2";

    public List<SelectListItem> OwnerOptions() =>
        Enum.GetValues<Owner>().Select(o => new SelectListItem(Name(o), o.ToString())).ToList();

    public static string Css(Owner o) => o switch
    {
        Owner.Parent1 => "p1",
        Owner.Parent2 => "p2",
        Owner.Both => "both",
        _ => "none",
    };

    // A coloured dot plus the name, so colour never carries the meaning alone. Append() HTML-encodes the name.
    public IHtmlContent Chip(Owner o) =>
        new HtmlContentBuilder().AppendHtml($"<span class=\"who who-{Css(o)}\">").Append(Name(o)).AppendHtml("</span>");
}
