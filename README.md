This app is called: Morrow — Make room for what matters.

A polished, single-user task manager built with ASP.NET Core Razor Pages and SQLite. Your task data stays in a local SQLite database and survives container restarts through a Docker named volume.

## Run with Docker

From this directory, run:

```sh
docker compose up --build -d
```

Open [http://localhost:8080](http://localhost:8080). Stop the app with `docker compose down`. Your data remains in the `taskflow-data` volume. To remove the app and its saved data, run `docker compose down -v`.

## Features

- Dashboard with open, due today, and completed task summaries
- Today, Upcoming, All tasks, and Completed views
- Create, edit, complete, and delete tasks
- Notes, due dates, categories, and priorities
- Search and sort the current task list
- Responsive layout for desktop and mobile
- SQLite database persisted in Docker

## Configuration

The database defaults to `data/taskflow.db` when running locally. Set `TASKFLOW_DB` to use another path. In Docker Compose, the database is stored at `/app/data/taskflow.db` in the persistent `taskflow-data` volume.

## Run locally

Install the .NET 10 SDK, then run:

```sh
dotnet run
```

The app prints its local URL in the terminal. Local database files are created under `data/`.
