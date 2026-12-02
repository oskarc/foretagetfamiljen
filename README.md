# Företaget Familjen

A small web app for two parents who share the work of running a home. It keeps track of who owns which responsibility and what each of you has to do and when, and it guides a weekly and a monthly family meeting.

The name means "The Family Company". The interface is in Swedish.

## What it does

| Page | What you use it for |
|---|---|
| **Översikt** | The overview: what is coming up, what there is to do, and the plan for the week. |
| **Möten** | A guided weekly and monthly meeting, one step at a time. Every meeting is saved, and the page shows trends over the last 12 weeks. |
| **Att göra** | What each person has to do within a timeframe you pick. |
| **Kalender** | Events by week and by month, including birthdays that repeat every year. |
| **Årshjul** | A wheel of the year with everything that repeats. |
| **Veckoschema** | The turns that repeat every week, and who takes them. |
| **Ansvar** | Every responsibility in the home, grouped by area. Each has an owner and a short guide to what owning it means. |
| **Inställningar** | Settings, such as the names of the two parents. |

The app starts with a list of 89 common responsibilities in 13 areas, written for a family with young children. You hand them out, change them, and remove the ones that do not apply to you.

## Run it

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```
dotnet dev-certs https --trust
dotnet run --project src/ForetagetFamiljen
```

The first command is needed once, so that your browser accepts https on your own computer. Then open https://localhost:7250.

There is no login. The app is meant to run on your own computer and only answers on `localhost`. Do not put it on the open internet as it is.

## Your data

Everything is stored in one SQLite file in your local app-data folder. On Windows that is `%LocalAppData%\ForetagetFamiljen\familjen.db`. The file is created the first time you start the app. Before an update changes the structure of the database, the app saves a copy next to it, with a name ending in `.bak`.

To use another file, set the environment variable `ConnectionStrings__Familj`, for example to `Data Source=C:\somewhere\test.db`.

## Tests

```
dotnet test
```

## Built with

ASP.NET Core Razor Pages, Entity Framework Core, SQLite, Bootstrap and jQuery.

## License

[MIT](LICENSE). The libraries bundled in `src/ForetagetFamiljen/wwwroot/lib` keep their own licenses.
