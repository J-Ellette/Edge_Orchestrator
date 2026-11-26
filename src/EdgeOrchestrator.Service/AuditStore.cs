using Microsoft.Data.Sqlite;

namespace EdgeOrchestrator.Service;

public sealed class AuditStore
{
    private readonly string _path;
    private readonly string _connectionString;

    public AuditStore()
    {
        var root = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
        if (string.IsNullOrWhiteSpace(root))
            root = AppContext.BaseDirectory;
        var folder = Path.Combine(root, "EdgeOrchestrator");
        Directory.CreateDirectory(folder);
        _path = Path.Combine(folder, "edge-orchestrator.db");
        _connectionString = new SqliteConnectionStringBuilder { DataSource = _path }.ToString();
    }

    public void Initialize()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS audit (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                timestamp TEXT NOT NULL,
                source TEXT NOT NULL,
                action TEXT NOT NULL,
                target TEXT,
                verdict TEXT NOT NULL,
                rule TEXT NOT NULL,
                user_response TEXT,
                result TEXT,
                undo_state TEXT
            );
            CREATE TABLE IF NOT EXISTS findings (
                id TEXT PRIMARY KEY,
                timestamp TEXT NOT NULL,
                watcher TEXT NOT NULL,
                kind TEXT NOT NULL,
                severity TEXT NOT NULL,
                payload TEXT NOT NULL
            );
            """;
        command.ExecuteNonQuery();
    }

    public void WriteDecision(string source, string action, string target, string verdict, string rule)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO audit(timestamp, source, action, target, verdict, rule)
            VALUES($timestamp, $source, $action, $target, $verdict, $rule)
            """;
        command.Parameters.AddWithValue("$timestamp", DateTimeOffset.UtcNow.ToString("O"));
        command.Parameters.AddWithValue("$source", source);
        command.Parameters.AddWithValue("$action", action);
        command.Parameters.AddWithValue("$target", target);
        command.Parameters.AddWithValue("$verdict", verdict);
        command.Parameters.AddWithValue("$rule", rule);
        command.ExecuteNonQuery();
    }

    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        return connection;
    }
}
