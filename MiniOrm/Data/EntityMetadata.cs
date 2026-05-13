using System.Reflection;

namespace MiniOrm.Data;

public class ColumnMetadata
{
    public required PropertyInfo Property { get; init; }
    public required string ColumnName { get; init; }
    public required string PostgreSqlType { get; init; }
    public required bool IsNullable { get; init; }
    public required bool IsPrimaryKey { get; init; }
}

public class EntityMetadata
{
    public required Type EntityType { get; init; }
    public required string TableName { get; init; }
    public required ColumnMetadata PrimaryKey { get; init; }
    public required List<ColumnMetadata> Columns { get; init; }
}
