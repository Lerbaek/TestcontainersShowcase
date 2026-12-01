using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using BookCatalogue;
using Showcase.Support;

namespace HttpService.Tests;

public sealed class BookApiTests(
    HttpServiceFixture fixture,
    ITestOutputHelper output) : IClassFixture<HttpServiceFixture>
{
    [Fact]
    public async Task GetBooks_SeededCatalogue_ReturnsBooks()
    {
        // Arrange
        output.WriteLine($"Shared SQL container: {fixture.ContainerId}");
        using var client = fixture.Factory.CreateClient();
        var cancellationToken = TestContext.Current.CancellationToken;

        // Act
        using var response = await client.GetAsync("/books", cancellationToken);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var books = await response.Content.ReadFromJsonAsync<Book[]>(cancellationToken);

        books.Should().Equal([
            new Book(CatalogueSeed.FirstBookId, CatalogueSeed.FirstBookTitle),
            new Book(CatalogueSeed.SecondBookId, CatalogueSeed.SecondBookTitle)
        ]);
    }

    [Fact]
    public async Task GetBook_MissingId_ReturnsNotFound()
    {
        // Arrange
        output.WriteLine($"Shared SQL container: {fixture.ContainerId}");
        using var client = fixture.Factory.CreateClient();

        // Act
        using var response = await client.GetAsync("/books/404", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
