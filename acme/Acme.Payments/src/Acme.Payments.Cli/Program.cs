using Acme.Payments.Infrastructure.Migrations;
using Microsoft.Extensions.Configuration;

var configuration = new ConfigurationBuilder()
    .AddJsonFile("appsettings.json", optional: true)
    .AddEnvironmentVariables()
    .Build();
    
var connectionString = configuration.GetConnectionString("postgres") 
                       ?? configuration["ConnectionStrings"]
                       ?? throw new InvalidOperationException("Missing connection string");

if (args.Length == 0)
{
    Console.WriteLine("🤖Usage:");
    Console.WriteLine(" 🚀migrate");
    return;
}

var command = args[0].ToLowerInvariant();

if (command == "migrate")
{
    var root = FindSolutionRoot(AppContext.BaseDirectory);
    var migrationsDir = Path.Combine(root, "src", "db", "migrations");
    var runner = new SqlMigrationRunner(connectionString);
    await runner.ApplyMigrationsAsync(migrationsDir);
    return;
}

Console.Error.WriteLine($"Unknown command: {command}");
Environment.Exit(1);

static string FindSolutionRoot(string startPath)
{
    var dir = new DirectoryInfo(startPath);

    while (dir is not null)
    {
        if (dir.GetFiles("*.sln", SearchOption.TopDirectoryOnly).Length > 0
            || dir.GetFiles("*.slnx", SearchOption.TopDirectoryOnly).Length > 0)
        {
            return dir.FullName;
        }

        dir = dir.Parent;
    }

    throw new InvalidOperationException("Could not find solution root directory");
}