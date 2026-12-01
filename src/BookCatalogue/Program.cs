using BookCatalogue;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("Catalogue");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Set ConnectionStrings:Catalogue (or ConnectionStrings__Catalogue) before starting BookCatalogue.");
}

builder.Services.AddSingleton(new BookStore(connectionString));
var app = builder.Build();

app.MapGet(
    "/books",
    (BookStore store, CancellationToken cancellationToken) => store.ListAsync(cancellationToken));

app.MapGet(
    "/books/{id:int}",
    async Task<IResult> (int id, BookStore store, CancellationToken cancellationToken) =>
    {
        var book = await store.FindAsync(id, cancellationToken);
        return book is null ? Results.NotFound() : Results.Ok(book);
    });

app.MapPost(
    "/books",
    async (Book book, BookStore store, CancellationToken cancellationToken) =>
    {
        await store.AddAsync(book, cancellationToken);
        return Results.Created($"/books/{book.Id}", book);
    });

app.Run();

public partial class Program;
