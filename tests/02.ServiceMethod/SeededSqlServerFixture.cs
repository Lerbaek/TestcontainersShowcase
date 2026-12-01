using Showcase.Support;
using Testcontainers.MsSql;

namespace ServiceMethod.Tests;

// Sharing is safe here because every test is read-only; the fixture does not reset data.
public sealed class SeededSqlServerFixture : IAsyncLifetime
{
    private readonly MsSqlContainer sql;
    private string? connectionString;

    public SeededSqlServerFixture()
    {
        var images = DemoImages.Configure();

        sql = new MsSqlBuilder(images.SqlServer)
            .WithEnvironment("MSSQL_PID", "Developer")
            .Build();
    }

    public string ContainerId => sql.Id;

    public string ConnectionString => connectionString
        ?? throw new InvalidOperationException("The SQL fixture has not been initialized.");

    public async ValueTask InitializeAsync()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await sql.StartAsync(cancellationToken);

        connectionString = await CatalogueDatabase.CreateAsync(
            sql.GetConnectionString(),
            true,
            cancellationToken);
    }

    public ValueTask DisposeAsync() => sql.DisposeAsync();
}
