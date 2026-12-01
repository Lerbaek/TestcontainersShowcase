using System.Data;
using Microsoft.Data.SqlClient;

namespace Showcase.Support;

public static class CatalogueDatabase
{
    public const string DatabaseName = "BookCatalogue";

    public static async Task<string> CreateAsync(
        string serverConnectionString,
        bool seed,
        CancellationToken cancellationToken)
    {
        await using (var server = new SqlConnection(serverConnectionString))
        {
            await server.OpenAsync(cancellationToken);
            await using var createDatabase = new SqlCommand($"CREATE DATABASE {DatabaseName};", server);
            await createDatabase.ExecuteNonQueryAsync(cancellationToken);
        }

        var connectionString = new SqlConnectionStringBuilder(serverConnectionString)
        {
            InitialCatalog = DatabaseName
        }.ConnectionString;

        await using var catalogue = new SqlConnection(connectionString);
        await catalogue.OpenAsync(cancellationToken);

        await using var createTable = new SqlCommand(
            """
            CREATE TABLE dbo.Books (
                Id int NOT NULL PRIMARY KEY,
                Title nvarchar(200) NOT NULL
            );
            """,
            catalogue);

        await createTable.ExecuteNonQueryAsync(cancellationToken);

        if (seed)
        {
            await using var insert = new SqlCommand(
                """
                INSERT INTO dbo.Books (Id, Title)
                VALUES (@FirstId, @FirstTitle), (@SecondId, @SecondTitle);
                """,
                catalogue);

            insert.Parameters.Add("@FirstId", SqlDbType.Int).Value = CatalogueSeed.FirstBookId;

            insert.Parameters.Add(
                "@FirstTitle",
                SqlDbType.NVarChar,
                200).Value = CatalogueSeed.FirstBookTitle;

            insert.Parameters.Add("@SecondId", SqlDbType.Int).Value = CatalogueSeed.SecondBookId;

            insert.Parameters.Add(
                "@SecondTitle",
                SqlDbType.NVarChar,
                200).Value = CatalogueSeed.SecondBookTitle;

            await insert.ExecuteNonQueryAsync(cancellationToken);
        }

        return connectionString;
    }
}
