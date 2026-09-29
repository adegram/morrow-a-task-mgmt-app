using Microsoft.Data.Sqlite;
using Taskflow.Models;

namespace Taskflow.Data;

public sealed class TaskStore
{
    private readonly string _connectionString;

    public TaskStore(IConfiguration configuration, IWebHostEnvironment environment)
    {
        var configuredPath = configuration["TASKFLOW_DB"];
        var path = string.IsNullOrWhiteSpace(configuredPath)
            ? Path.Combine(environment.ContentRootPath, "data", "taskflow.db")
            : configuredPath;
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
        _connectionString = new SqliteConnectionStringBuilder { DataSource = path }.ToString();
    }

    private SqliteConnection Connect() => new(_connectionString);

    public async Task InitializeAsync()
    {
        await using var db = Connect();
        await db.OpenAsync();
        var command = db.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS Tasks (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Title TEXT NOT NULL CHECK(length(Title) BETWEEN 1 AND 180),
                Notes TEXT NULL,
                Category TEXT NOT NULL DEFAULT 'Personal',
                Priority TEXT NOT NULL DEFAULT 'Medium',
                DueDate TEXT NULL,
                IsCompleted INTEGER NOT NULL DEFAULT 0,
                CreatedAt TEXT NOT NULL DEFAULT (strftime('%Y-%m-%dT%H:%M:%fZ','now'))
            );
            CREATE INDEX IF NOT EXISTS IX_Tasks_DueDate ON Tasks(DueDate);
            CREATE INDEX IF NOT EXISTS IX_Tasks_IsCompleted ON Tasks(IsCompleted);
            """;
        await command.ExecuteNonQueryAsync();
    }

    public async Task<List<TaskItem>> GetAllAsync()
    {
        var tasks = new List<TaskItem>();
        await using var db = Connect();
        await db.OpenAsync();
        var command = db.CreateCommand();
        command.CommandText = "SELECT Id, Title, Notes, Category, Priority, DueDate, IsCompleted, CreatedAt FROM Tasks ORDER BY IsCompleted, CASE WHEN DueDate IS NULL THEN 1 ELSE 0 END, DueDate, CreatedAt DESC";
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            tasks.Add(new TaskItem
            {
                Id = reader.GetInt64(0), Title = reader.GetString(1),
                Notes = reader.IsDBNull(2) ? null : reader.GetString(2),
                Category = reader.GetString(3), Priority = reader.GetString(4),
                DueDate = reader.IsDBNull(5) ? null : DateTime.Parse(reader.GetString(5)),
                IsCompleted = reader.GetInt64(6) != 0,
                CreatedAt = DateTime.Parse(reader.GetString(7), null, System.Globalization.DateTimeStyles.RoundtripKind)
            });
        }
        return tasks;
    }

    public async Task AddAsync(string title, string? notes, string category, string priority, DateTime? dueDate)
    {
        await using var db = Connect();
        await db.OpenAsync();
        var command = db.CreateCommand();
        command.CommandText = "INSERT INTO Tasks (Title, Notes, Category, Priority, DueDate) VALUES ($title, $notes, $category, $priority, $dueDate)";
        command.Parameters.AddWithValue("$title", title.Trim());
        command.Parameters.AddWithValue("$notes", (object?)notes?.Trim() ?? DBNull.Value);
        command.Parameters.AddWithValue("$category", NormalizeCategory(category));
        command.Parameters.AddWithValue("$priority", NormalizePriority(priority));
        command.Parameters.AddWithValue("$dueDate", dueDate is null ? DBNull.Value : dueDate.Value.ToString("yyyy-MM-dd"));
        await command.ExecuteNonQueryAsync();
    }

    public async Task UpdateAsync(long id, string title, string? notes, string category, string priority, DateTime? dueDate)
    {
        await using var db = Connect();
        await db.OpenAsync();
        var command = db.CreateCommand();
        command.CommandText = "UPDATE Tasks SET Title=$title, Notes=$notes, Category=$category, Priority=$priority, DueDate=$dueDate WHERE Id=$id";
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$title", title.Trim());
        command.Parameters.AddWithValue("$notes", (object?)notes?.Trim() ?? DBNull.Value);
        command.Parameters.AddWithValue("$category", NormalizeCategory(category));
        command.Parameters.AddWithValue("$priority", NormalizePriority(priority));
        command.Parameters.AddWithValue("$dueDate", dueDate is null ? DBNull.Value : dueDate.Value.ToString("yyyy-MM-dd"));
        await command.ExecuteNonQueryAsync();
    }

    public async Task ToggleAsync(long id)
    {
        await using var db = Connect(); await db.OpenAsync();
        var command = db.CreateCommand();
        command.CommandText = "UPDATE Tasks SET IsCompleted = CASE IsCompleted WHEN 0 THEN 1 ELSE 0 END WHERE Id=$id";
        command.Parameters.AddWithValue("$id", id);
        await command.ExecuteNonQueryAsync();
    }

    public async Task DeleteAsync(long id)
    {
        await using var db = Connect(); await db.OpenAsync();
        var command = db.CreateCommand(); command.CommandText = "DELETE FROM Tasks WHERE Id=$id";
        command.Parameters.AddWithValue("$id", id); await command.ExecuteNonQueryAsync();
    }

    private static string NormalizeCategory(string? category) => category is "Work" or "Personal" or "Learning" or "Health" ? category : "Personal";
    private static string NormalizePriority(string? priority) => priority is "Low" or "Medium" or "High" ? priority : "Medium";
}
