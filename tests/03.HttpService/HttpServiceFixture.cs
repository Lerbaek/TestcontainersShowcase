using Showcase.Support;
using Testcontainers.MsSql;

namespace HttpService.Tests;

public sealed class HttpServiceFixture : IAsyncLifetime
{
    private readonly MsSqlContainer sql;
    private BookApiFactory? factory;

    public HttpServiceFixture()
    {
        var images = DemoImages.Configure();

        sql = new MsSqlBuilder(images.SqlServer)
            .WithEnvironment("MSSQL_PID", "Developer")
            .Build();
    }

    public string ContainerId => sql.Id;

    public BookApiFactory Factory => factory
        ?? throw new InvalidOperationException("The HTTP fixture has not been initialized.");

    public async ValueTask InitializeAsync()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await sql.StartAsync(cancellationToken);

        var connectionString = await CatalogueDatabase.CreateAsync(
            sql.GetConnectionString(),
            true,
            cancellationToken);

        factory = new BookApiFactory(connectionString);
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (factory is not null)
            {
                await factory.DisposeAsync();
            }
        }
        finally
        {
            await sql.DisposeAsync();
        }
    }
}
