using System.Data;
using System.Diagnostics;
using AwesomeAssertions;
using Microsoft.Data.SqlClient;
using Testcontainers.MsSql;

namespace ContainerBasics.Tests;

public sealed class ContainerBasicsTests(ITestOutputHelper output)
{
    private const string SqlServerImage = "mcr.microsoft.com/mssql/server:2022-CU28-ubuntu-22.04";
    private const int AddedBookId = 3;
    private const string AddedBookTitle = "Fresh Containers";

    [Fact]
    public async Task Query_FreshContainer_ReturnsOne()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var sql = new MsSqlBuilder(SqlServerImage).Build();
        await sql.StartAsync(cancellationToken);
        output.WriteLine($"SQL container: {sql.Id}");
        var connectionString = sql.GetConnectionString();
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var query = new SqlCommand("SELECT 1;", connection);

        // Act
        var result = await query.ExecuteScalarAsync(cancellationToken);

        // Assert
        result.Should().Be(1);

        if (Debugger.IsAttached)
        {
            var connectionDetails = new SqlConnectionStringBuilder(connectionString);
            Debug.WriteLine($"SQL Server (host,port): {connectionDetails.DataSource}");
            Debug.WriteLine($"Database: {connectionDetails.InitialCatalog}");
            Debug.WriteLine($"Username: {connectionDetails.UserID}");
            Debug.WriteLine($"Password: {connectionDetails.Password}");
            Debugger.Break();
        }
    }

    [Fact]
    public async Task Insert_SeededContainer_PersistsBook()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var sql = new MsSqlBuilder(SqlServerImage).Build();
        await sql.StartAsync(cancellationToken);
        output.WriteLine($"SQL container: {sql.Id}");

        await using (var server = new SqlConnection(sql.GetConnectionString()))
        {
            await server.OpenAsync(cancellationToken);
            await using var createDatabase = new SqlCommand("CREATE DATABASE BookCatalogue;", server);
            await createDatabase.ExecuteNonQueryAsync(cancellationToken);
        }

        var connectionString = new SqlConnectionStringBuilder(sql.GetConnectionString())
        {
            InitialCatalog = "BookCatalogue"
        }.ConnectionString;

        await using (var connection = new SqlConnection(connectionString))
        {
            await connection.OpenAsync(cancellationToken);

            await using var seed = new SqlCommand(
                """
                CREATE TABLE dbo.Books (
                    Id int NOT NULL PRIMARY KEY,
                    Title nvarchar(200) NOT NULL
                );
                INSERT INTO dbo.Books (Id, Title)
                VALUES (1, N'Container Testing'), (2, N'Reliable Services');
                """,
                connection);

            await seed.ExecuteNonQueryAsync(cancellationToken);

            // Act
            await using var insert = new SqlCommand(
                "INSERT INTO dbo.Books (Id, Title) VALUES (@Id, @Title);",
                connection);

            insert.Parameters.Add("@Id", SqlDbType.Int).Value = AddedBookId;

            insert.Parameters.Add(
                "@Title",
                SqlDbType.NVarChar,
                200).Value = AddedBookTitle;

            await insert.ExecuteNonQueryAsync(cancellationToken);

            // Assert
            await using var query = new SqlCommand(
                "SELECT Id, Title FROM dbo.Books ORDER BY Id;",
                connection);

            await using var reader = await query.ExecuteReaderAsync(cancellationToken);
            var books = new List<(int Id, string Title)>();

            while (await reader.ReadAsync(cancellationToken))
            {
                books.Add((reader.GetInt32(0), reader.GetString(1)));
            }

            books.Should().Equal([
                (1, "Container Testing"),
                (2, "Reliable Services"),
                (AddedBookId, AddedBookTitle)
            ]);
        }

        if (Debugger.IsAttached)
        {
            var connectionDetails = new SqlConnectionStringBuilder(connectionString);
            Debug.WriteLine($"SQL Server (host,port): {connectionDetails.DataSource}");
            Debug.WriteLine($"Database: {connectionDetails.InitialCatalog}");
            Debug.WriteLine($"Username: {connectionDetails.UserID}");
            Debug.WriteLine($"Password: {connectionDetails.Password}");
            Debugger.Break();
        }
    }
}
