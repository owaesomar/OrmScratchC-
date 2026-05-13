using Npgsql;
using System.Data;

namespace MiniOrm.Data;

public class DbSet<T> where T : new()
{
    private readonly NpgsqlConnection _connection;
    private readonly EntityMetadata _meta;

    public DbSet(NpgsqlConnection connection)
    {
        _connection = connection;
        _meta = TypeMapper.GetMetadata<T>();
    }

    public int Insert(T entity)
    {
        var cols = _meta.Columns.Where(c => !c.IsPrimaryKey).ToList();
        var names = string.Join(", ", cols.Select(c => c.ColumnName));
        var pars = string.Join(", ", cols.Select((c, i) => $"@p{i}"));
        var sql = $"INSERT INTO {_meta.TableName} ({names}) VALUES ({pars}) RETURNING {_meta.PrimaryKey.ColumnName};";

        using var cmd = new NpgsqlCommand(sql, _connection);
        for (int i = 0; i < cols.Count; i++)
            cmd.Parameters.AddWithValue($"p{i}", cols[i].Property.GetValue(entity) ?? DBNull.Value);

        var id = Convert.ToInt32(cmd.ExecuteScalar());
        _meta.PrimaryKey.Property.SetValue(entity, id);
        return id;
    }

    public T? FindById(int id)
    {
        var sql = $"SELECT * FROM {_meta.TableName} WHERE {_meta.PrimaryKey.ColumnName}=@id;";
        using var cmd = new NpgsqlCommand(sql, _connection);
        cmd.Parameters.AddWithValue("id", id);
        using var r = cmd.ExecuteReader();
        return r.Read() ? Map(r) : default;
    }

    public IEnumerable<T> GetAll()
    {
        var list = new List<T>();
        using var cmd = new NpgsqlCommand($"SELECT * FROM {_meta.TableName} ORDER BY {_meta.PrimaryKey.ColumnName};", _connection);
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(Map(r));
        return list;
    }

    public void Update(T entity)
    {
        var cols = _meta.Columns.Where(c => !c.IsPrimaryKey).ToList();
        var set = string.Join(", ", cols.Select((c, i) => $"{c.ColumnName}=@p{i}"));
        var sql = $"UPDATE {_meta.TableName} SET {set} WHERE {_meta.PrimaryKey.ColumnName}=@id;";

        using var cmd = new NpgsqlCommand(sql, _connection);
        for (int i = 0; i < cols.Count; i++)
            cmd.Parameters.AddWithValue($"p{i}", cols[i].Property.GetValue(entity) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("id", _meta.PrimaryKey.Property.GetValue(entity)!);
        cmd.ExecuteNonQuery();
    }

    public void Delete(int id)
    {
        using var cmd = new NpgsqlCommand($"DELETE FROM {_meta.TableName} WHERE {_meta.PrimaryKey.ColumnName}=@id;", _connection);
        cmd.Parameters.AddWithValue("id", id);
        cmd.ExecuteNonQuery();
    }

    private T Map(IDataRecord r)
    {
        var obj = new T();
        foreach (var c in _meta.Columns)
        {
            var value = r[c.ColumnName];
            c.Property.SetValue(obj, value == DBNull.Value ? null : value);
        }
        return obj;
    }
}
