using MiniOrm.Attributes;

namespace MiniOrm.Data;

public static class TypeMapper
{
    public static EntityMetadata GetMetadata<T>() => GetMetadata(typeof(T));

    public static EntityMetadata GetMetadata(Type type)
    {
        var table = type.GetCustomAttributes(typeof(TableAttribute), false)
            .Cast<TableAttribute>().FirstOrDefault()?.Name ?? type.Name.ToLower();

        var columns = type.GetProperties()
            .Select(p =>
            {
                var col = p.GetCustomAttributes(typeof(ColumnAttribute), false).Cast<ColumnAttribute>().FirstOrDefault();
                var pk = p.GetCustomAttributes(typeof(PrimaryKeyAttribute), false).Any();
                if (col == null && !pk) return null;

                var nullableType = Nullable.GetUnderlyingType(p.PropertyType);
                var actual = nullableType ?? p.PropertyType;

                return new ColumnMetadata
                {
                    Property = p,
                    ColumnName = col?.Name ?? p.Name.ToLower(),
                    PostgreSqlType = ToPostgres(actual, pk),
                    IsNullable = nullableType != null || (!p.PropertyType.IsValueType && p.PropertyType == typeof(string) && col?.Name != null && p.Name.EndsWith("?")),
                    IsPrimaryKey = pk
                };
            })
            .Where(x => x != null)
            .Cast<ColumnMetadata>()
            .ToList();

        var primaryKey = columns.FirstOrDefault(c => c.IsPrimaryKey)
            ?? throw new Exception($"{type.Name} needs a [PrimaryKey] property.");

        return new EntityMetadata
        {
            EntityType = type,
            TableName = table,
            PrimaryKey = primaryKey,
            Columns = columns
        };
    }

    public static string ToPostgres(Type type, bool primaryKey = false)
    {
        if (primaryKey && type == typeof(int)) return "SERIAL";
        if (type == typeof(int)) return "INTEGER";
        if (type == typeof(long)) return "BIGINT";
        if (type == typeof(float)) return "REAL";
        if (type == typeof(double)) return "DOUBLE PRECISION";
        if (type == typeof(decimal)) return "NUMERIC";
        if (type == typeof(bool)) return "BOOLEAN";
        if (type == typeof(DateTime)) return "TIMESTAMP";
        if (type == typeof(Guid)) return "UUID";
        if (type == typeof(string)) return "TEXT";
        throw new NotSupportedException($"Unsupported type: {type.Name}");
    }
}
