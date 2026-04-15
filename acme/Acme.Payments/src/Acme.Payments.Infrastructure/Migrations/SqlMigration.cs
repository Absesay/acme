namespace Acme.Payments.Infrastructure.Migrations;

public sealed record SqlMigration(string Version, string FilePath, string Sql);