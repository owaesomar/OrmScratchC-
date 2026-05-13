using MiniOrm.Migrations.Commands;

var conn = Environment.GetEnvironmentVariable("MINIORM_CONN");
if (string.IsNullOrWhiteSpace(conn))
{
    Console.WriteLine("Set MINIORM_CONN first.");
    return;
}

var runner = new MigrationRunner(conn);

if (args.Length < 2 || args[0] != "migrations")
{
    Console.WriteLine("Usage:");
    Console.WriteLine("dotnet run -- migrations add InitialCreate");
    Console.WriteLine("dotnet run -- migrations apply");
    Console.WriteLine("dotnet run -- migrations list");
    Console.WriteLine("dotnet run -- migrations rollback");
    return;
}

switch (args[1])
{
    case "add":
        runner.Add(args.Length > 2 ? args[2] : "Migration");
        break;
    case "apply":
        runner.Apply();
        break;
    case "list":
        runner.List();
        break;
    case "rollback":
        runner.Rollback();
        break;
    default:
        Console.WriteLine("Unknown command.");
        break;
}
