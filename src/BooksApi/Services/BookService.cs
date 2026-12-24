using BooksApi.DTOs;
using BooksApi.Models;
using BooksApi.Repositories;

namespace BooksApi.Services;

public class BookService(IBookRepository repository) : IBookService
{
    public async Task<List<BookResponse>> GetAllAsync(CancellationToken cancellationToken)
    {
        var books = await repository.GetAllAsync(cancellationToken);
        return books.Select(ToResponse).ToList();
    }

    public async Task<BookResponse?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var book = await repository.GetByIdAsync(id, cancellationToken);
        return book is null ? null : ToResponse(book);
    }

    public async Task<BookResponse> CreateAsync(BookRequest request, CancellationToken cancellationToken)
    {
        var book = ToBook(request);
        await repository.AddAsync(book, cancellationToken);
        return ToResponse(book);
    }

    public async Task<BookResponse?> UpdateAsync(int id, BookRequest request, CancellationToken cancellationToken)
    {
        var book = ToBook(request);
        book.Id = id;
        return await repository.UpdateAsync(book, cancellationToken) ? ToResponse(book) : null;
    }

    public Task<bool> DeleteAsync(int id, CancellationToken cancellationToken) =>
        repository.DeleteAsync(id, cancellationToken);

    // The controller has already validated the request, so required values are present.
    private static Book ToBook(BookRequest request) => new()
    {
        Title = request.Title!.Trim(),
        Author = request.Author!.Trim(),
        Isbn = string.IsNullOrWhiteSpace(request.Isbn) ? null : request.Isbn,
        PublishedYear = request.PublishedYear!.Value
    };

    private static BookResponse ToResponse(Book book) =>
        new(book.Id, book.Title, book.Author, book.Isbn, book.PublishedYear);
}
