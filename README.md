# Företaget Familjen

A small web app for two parents who share the work of running a home. It keeps track of who owns which responsibility and what each of you has to do and when, and it guides a weekly and a monthly family meeting.

The name means "The Family Company". The interface is in Swedish.

![The overview page: four key numbers, what there is to do in the next 14 days, who takes today's turns, and the plan for the week](docs/screenshots/oversikt.png)

The overview page. The family in the pictures is made up.

## What it does

| Page | What you use it for |
|---|---|
| **Översikt** | The overview: what is coming up, what there is to do, and the plan for the week. |
| **Möten** | A guided weekly and monthly meeting, one step at a time. Every meeting is saved, and the page shows trends over the last 12 weeks. |
| **Att göra** | What each person has to do within a timeframe you pick: every to-do that has a date. |
| **Kalender** | Events by week and by month, including birthdays that repeat every year. |
| **Årshjul** | A wheel of the year with everything that repeats. |
| **Rutiner** | The turns that repeat every week, and who takes them. |
| **Ansvar** | Every responsibility in the home, grouped by area. Each has an owner, a short guide to what owning it means, and its own list of to-dos. |
| **Inställningar** | Settings, such as the names of the two parents. |

The app starts with a list of 89 common responsibilities in 13 areas, written for a family with young children. You hand them out, change them, and remove the ones that do not apply to you.

Each responsibility comes with a list of what it includes, and those lines are to-dos from the start. Remove the ones that do not apply to you. A to-do without a date stays on the page of its responsibility. Give it a date, and it also shows on the overview, on the to-do page and in the meetings.

## Screenshots

**Veckomöte.** The weekly meeting, one step at a time. This step looks back at what you decided last time and what got done.

![A weekly meeting on step 2 of 7: the notes from the last meeting, last week's plan, what was ticked off, what is late, and the question "Did we do what we said?"](docs/screenshots/veckomote.png)

**Möten.** Trends from the saved meetings: how often you met, whether you did what you said, and how the responsibilities are shared over time.

![The meetings page with a card for each kind of meeting and the trends below](docs/screenshots/moten.png)

**Att göra.** What each person has to do, here within the next 14 days.

![The to-do page with one list for each parent, one for both, and one for what has no owner](docs/screenshots/attgora.png)

**Årshjul.** Everything that repeats during the year, month by month.

![The year wheel with a count for each month, and a card for each month listing birthdays and yearly tasks](docs/screenshots/arshjul.png)

## Run it

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```
dotnet dev-certs https --trust
dotnet run --project src/ForetagetFamiljen
```

The first command is needed once, so that your browser accepts https on your own computer. Then open https://localhost:7250.

There is no login. The app is meant to run on your own computer and only answers on `localhost`. Do not put it on the open internet as it is.

## Your data

Everything is stored in one SQLite file in your local app-data folder. On Windows that is `%LocalAppData%\ForetagetFamiljen\familjen.db`. The file is created the first time you start the app. Before an update changes the database, the app saves a copy next to it, with a name ending in `.bak`.

If you update from a version where the lines under "Vad ingår" were not yet to-dos, the first start adds them as to-dos, once. To-dos you remove after that stay removed.

To use another file, set the environment variable `ConnectionStrings__Familj`, for example to `Data Source=C:\somewhere\test.db`.

## Tests

```
dotnet test
```

## Built with

ASP.NET Core Razor Pages, Entity Framework Core, SQLite, Bootstrap and jQuery.

## License

[MIT](LICENSE). The libraries bundled in `src/ForetagetFamiljen/wwwroot/lib` and the typeface in `src/ForetagetFamiljen/wwwroot/fonts` (Familjen Grotesk, SIL Open Font License) keep their own licenses.
