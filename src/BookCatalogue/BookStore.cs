using System.Data;
using Microsoft.Data.SqlClient;

namespace BookCatalogue;

public sealed class BookStore(string connectionString)
{
    public async Task<IReadOnlyList<Book>> ListAsync(CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var query = new SqlCommand(
            "SELECT Id, Title FROM dbo.Books ORDER BY Id;",
            connection);

        await using var reader = await query.ExecuteReaderAsync(cancellationToken);
        var books = new List<Book>();

        while (await reader.ReadAsync(cancellationToken))
        {
            books.Add(new Book(reader.GetInt32(0), reader.GetString(1)));
        }

        return books;
    }

    public async Task<Book?> FindAsync(int id, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var query = new SqlCommand(
            "SELECT Id, Title FROM dbo.Books WHERE Id = @Id;",
            connection);

        query.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        await using var reader = await query.ExecuteReaderAsync(cancellationToken);

        return await reader.ReadAsync(cancellationToken)
            ? new Book(reader.GetInt32(0), reader.GetString(1))
            : null;
    }

    public async Task AddAsync(Book book, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var insert = new SqlCommand(
            "INSERT INTO dbo.Books (Id, Title) VALUES (@Id, @Title);",
            connection);

        insert.Parameters.Add("@Id", SqlDbType.Int).Value = book.Id;

        insert.Parameters.Add(
            "@Title",
            SqlDbType.NVarChar,
            200).Value = book.Title;

        await insert.ExecuteNonQueryAsync(cancellationToken);
    }
}
