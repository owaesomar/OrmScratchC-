using MiniOrm.Data;
using Npgsql;

namespace MiniOrm.Migrations.Commands;

public class MigrationRunner
{
    private readonly string _conn;
    private readonly string _dir = Path.Combine(AppContext.BaseDirectory, "Migrations");

    public MigrationRunner(string conn)
    {
        _conn = conn;
        Directory.CreateDirectory(_dir);
    }

    public void Add(string name)
    {
        var file = Path.Combine(_dir, $"{DateTime.Now:yyyyMMddHHmmss}_{name}.sql");
        var entities = new[] { typeof(MiniOrm.Models.Product), typeof(MiniOrm.Models.Order) };

        var up = new List<string>();
        var down = new List<string>();

        foreach (var e in entities)
        {
            var m = TypeMapper.GetMetadata(e);
            var cols = m.Columns.Select(c =>
            {
                if (c.IsPrimaryKey) return $"    {c.ColumnName} {c.PostgreSqlType} PRIMARY KEY";
                return $"    {c.ColumnName} {c.PostgreSqlType} {(c.IsNullable ? "NULL" : "NOT NULL")}";
            });
            up.Add($"CREATE TABLE IF NOT EXISTS {m.TableName} (\n{string.Join(",\n", cols)}\n);");
            down.Insert(0, $"DROP TABLE IF EXISTS {m.TableName};");
        }

        File.WriteAllText(file, $"-- up\n{string.Join("\n\n", up)}\n\n-- down\n{string.Join("\n\n", down)}\n");
        Console.WriteLine($"Created migration: {file}");
    }

    public void Apply()
    {
        using var con = new NpgsqlConnection(_conn);
        con.Open();
        EnsureTable(con);

        foreach (var file in Directory.GetFiles(_dir, "*.sql").OrderBy(x => x))
        {
            var name = Path.GetFileName(file);
            if (IsApplied(con, name)) continue;

            RunSql(con, GetSection(File.ReadAllText(file), "up"));
            using var cmd = new NpgsqlCommand("INSERT INTO __migrations(name, applied_at) VALUES(@n, NOW())", con);
            cmd.Parameters.AddWithValue("n", name);
            cmd.ExecuteNonQuery();
            Console.WriteLine($"Applied: {name}");
        }
    }

    public void List()
    {
        using var con = new NpgsqlConnection(_conn);
        con.Open();
        EnsureTable(con);

        foreach (var file in Directory.GetFiles(_dir, "*.sql").OrderBy(x => x))
        {
            var name = Path.GetFileName(file);
            Console.WriteLine($"{name} [{(IsApplied(con, name) ? "applied" : "pending")}]");
        }
    }

    public void Rollback()
    {
        using var con = new NpgsqlConnection(_conn);
        con.Open();
        EnsureTable(con);

        using var latest = new NpgsqlCommand("SELECT name FROM __migrations ORDER BY applied_at DESC LIMIT 1", con);
        var name = latest.ExecuteScalar() as string;
        if (name == null) { Console.WriteLine("No migrations to rollback."); return; }

        var file = Path.Combine(_dir, name);
        RunSql(con, GetSection(File.ReadAllText(file), "down"));

        using var del = new NpgsqlCommand("DELETE FROM __migrations WHERE name=@n", con);
        del.Parameters.AddWithValue("n", name);
        del.ExecuteNonQuery();

        Console.WriteLine($"Rolled back: {name}");
    }

    private void EnsureTable(NpgsqlConnection con) =>
        new NpgsqlCommand("CREATE TABLE IF NOT EXISTS __migrations(id SERIAL PRIMARY KEY, name TEXT NOT NULL UNIQUE, applied_at TIMESTAMP NOT NULL);", con).ExecuteNonQuery();

    private bool IsApplied(NpgsqlConnection con, string name)
    {
        using var cmd = new NpgsqlCommand("SELECT COUNT(*) FROM __migrations WHERE name=@n", con);
        cmd.Parameters.AddWithValue("n", name);
        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
    }

    private void RunSql(NpgsqlConnection con, string sql)
    {
        if (string.IsNullOrWhiteSpace(sql)) return;
        using var cmd = new NpgsqlCommand(sql, con);
        cmd.ExecuteNonQuery();
    }

    private string GetSection(string text, string section)
    {
        var up = text.IndexOf("-- up", StringComparison.OrdinalIgnoreCase);
        var down = text.IndexOf("-- down", StringComparison.OrdinalIgnoreCase);
        return section == "up"
            ? text[(up + 5)..down].Trim()
            : text[(down + 7)..].Trim();
    }
}
