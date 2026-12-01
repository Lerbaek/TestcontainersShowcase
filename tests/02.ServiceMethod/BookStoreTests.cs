using AwesomeAssertions;
using BookCatalogue;
using Showcase.Support;

namespace ServiceMethod.Tests;

public sealed class BookStoreTests(
    SeededSqlServerFixture fixture,
    ITestOutputHelper output) : IClassFixture<SeededSqlServerFixture>
{
    private const int MissingBookId = 404;

    [Fact]
    public async Task ListAsync_SeededCatalogue_ReturnsBooks()
    {
        // Arrange
        output.WriteLine($"Shared SQL container: {fixture.ContainerId}");
        var store = new BookStore(fixture.ConnectionString);

        // Act
        var books = await store.ListAsync(TestContext.Current.CancellationToken);

        // Assert
        books.Should().Equal([
            new Book(CatalogueSeed.FirstBookId, CatalogueSeed.FirstBookTitle),
            new Book(CatalogueSeed.SecondBookId, CatalogueSeed.SecondBookTitle)
        ]);
    }

    [Theory]
    [InlineData(CatalogueSeed.FirstBookId, CatalogueSeed.FirstBookTitle)]
    [InlineData(MissingBookId, null)]
    public async Task FindAsync_ExistingOrMissingId_ReturnsExpectedBook(int id, string? expectedTitle)
    {
        // Arrange
        output.WriteLine($"Shared SQL container: {fixture.ContainerId}");
        var store = new BookStore(fixture.ConnectionString);

        // Act
        var book = await store.FindAsync(id, TestContext.Current.CancellationToken);

        // Assert
        if (expectedTitle is null)
        {
            book.Should().BeNull();
        }
        else
        {
            book.Should().Be(new Book(id, expectedTitle));
        }
    }
}
