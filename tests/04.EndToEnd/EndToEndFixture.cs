using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using DotNet.Testcontainers.Networks;
using Microsoft.Data.SqlClient;
using Showcase.Support;
using Testcontainers.MsSql;

namespace EndToEnd.Tests;

public sealed class EndToEndFixture : IAsyncLifetime
{
    private const ushort ApiPort = 8080;
    private const string SqlAlias = "sqlserver";
    private readonly ImageProfile images;
    private readonly INetwork network;
    private readonly MsSqlContainer sql;
    private IContainer? api;
    private string? connectionString;

    public EndToEndFixture()
    {
        images = DemoImages.Configure();

        network = new NetworkBuilder()
            .WithName($"testcontainers-showcase-{Guid.NewGuid():N}")
            .Build();

        sql = new MsSqlBuilder(images.SqlServer)
            .WithEnvironment("MSSQL_PID", "Developer")
            .WithNetwork(network)
            .WithNetworkAliases(SqlAlias)
            .Build();
    }

    private IContainer Api => api
        ?? throw new InvalidOperationException("The API fixture has not been initialized.");

    public string ApiContainerId => Api.Id;
    public string SqlContainerId => sql.Id;
    public string NetworkName => network.Name;

    public string ConnectionString => connectionString
        ?? throw new InvalidOperationException("The SQL fixture has not been initialized.");

    public Uri BaseAddress => new UriBuilder(
        Uri.UriSchemeHttp,
        Api.Hostname,
        Api.GetMappedPublicPort(ApiPort)).Uri;

    public async ValueTask InitializeAsync()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await network.CreateAsync(cancellationToken);
        await sql.StartAsync(cancellationToken);

        connectionString = await CatalogueDatabase.CreateAsync(
            sql.GetConnectionString(),
            true,
            cancellationToken);

        // Containers use the alias/internal port; the test uses the host/mapped port.
        var apiConnectionString = new SqlConnectionStringBuilder(ConnectionString)
        {
            DataSource = $"{SqlAlias},1433"
        }.ConnectionString;

        api = new ContainerBuilder(images.ApiImage)
            .WithImagePullPolicy(image => image is not null
                ? false
                : throw new InvalidOperationException(
                    $"Missing local API image '{images.ApiImage}'. Run Prepare-Demo.ps1 -Profile {images.Name} before stage 4."))
            .WithNetwork(network)
            .WithEnvironment("ConnectionStrings__Catalogue", apiConnectionString)
            .WithPortBinding(ApiPort, true)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(
                request => request.ForPort(ApiPort).ForPath("/books")))
            .Build();

        await api.StartAsync(cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (api is not null)
            {
                await api.DisposeAsync();
            }
        }
        finally
        {
            try
            {
                await sql.DisposeAsync();
            }
            finally
            {
                await network.DisposeAsync();
            }
        }
    }
}
