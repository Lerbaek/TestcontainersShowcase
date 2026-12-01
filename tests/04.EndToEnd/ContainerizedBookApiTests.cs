using System.Data;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using BookCatalogue;
using Microsoft.Data.SqlClient;
using Showcase.Support;

namespace EndToEnd.Tests;

public sealed class ContainerizedBookApiTests(
    EndToEndFixture fixture,
    ITestOutputHelper output) : IClassFixture<EndToEndFixture>
{
    private const int AddedBookId = 3;
    private const string AddedBookTitle = "Containerized Services";

    [Fact]
    public async Task PostBook_ContainerizedApi_PersistsAndReturnsBook()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var connectionString = fixture.ConnectionString;
        var addedBook = new Book(AddedBookId, AddedBookTitle);
        using var client = new HttpClient { BaseAddress = fixture.BaseAddress };
        output.WriteLine($"API container: {fixture.ApiContainerId}");
        output.WriteLine($"SQL container: {fixture.SqlContainerId}");
        output.WriteLine($"Network: {fixture.NetworkName}");
        output.WriteLine($"Host SQL connection: {connectionString}");

        // Act
        using var response = await client.PostAsJsonAsync(
            "/books",
            addedBook,
            cancellationToken);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location.Should().Be(new Uri($"/books/{AddedBookId}", UriKind.Relative));
        using var created = await client.GetAsync(response.Headers.Location, cancellationToken);
        created.StatusCode.Should().Be(HttpStatusCode.OK);
        var returnedBook = await created.Content.ReadFromJsonAsync<Book>(cancellationToken);
        returnedBook.Should().Be(addedBook);
        using var catalogue = await client.GetAsync("/books", cancellationToken);
        catalogue.StatusCode.Should().Be(HttpStatusCode.OK);
        var books = await catalogue.Content.ReadFromJsonAsync<Book[]>(cancellationToken);

        books.Should().Equal([
            new Book(CatalogueSeed.FirstBookId, CatalogueSeed.FirstBookTitle),
            new Book(CatalogueSeed.SecondBookId, CatalogueSeed.SecondBookTitle),
            addedBook
        ]);

        await using (var connection = new SqlConnection(connectionString))
        {
            await connection.OpenAsync(cancellationToken);

            await using var query = new SqlCommand(
                "SELECT Id, Title FROM dbo.Books WHERE Id = @Id;",
                connection);

            query.Parameters.Add("@Id", SqlDbType.Int).Value = AddedBookId;
            await using var reader = await query.ExecuteReaderAsync(cancellationToken);
            (await reader.ReadAsync(cancellationToken)).Should().BeTrue();
            new Book(reader.GetInt32(0), reader.GetString(1)).Should().Be(addedBook);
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
