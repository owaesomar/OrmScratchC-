using Npgsql;
using System.Reflection;

namespace MiniOrm.Data;

public abstract class DbContext : IDisposable
{
    protected readonly NpgsqlConnection Connection;

    protected DbContext(string connectionString)
    {
        Connection = new NpgsqlConnection(connectionString);
        Connection.Open();
        RegisterDbSets();
    }

    private void RegisterDbSets()
    {
        var props = GetType().GetProperties()
            .Where(p => p.PropertyType.IsGenericType && p.PropertyType.GetGenericTypeDefinition() == typeof(DbSet<>));

        foreach (var prop in props)
        {
            var set = Activator.CreateInstance(prop.PropertyType, Connection);
            prop.SetValue(this, set);
        }
    }

    public void Dispose() => Connection.Dispose();
}
