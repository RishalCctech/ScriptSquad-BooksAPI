using BooksApi.DTOs;
using BooksApi.Models;
using BooksApi.Repositories;
using BooksApi.Services;

namespace BooksApi.Tests.Services;

public class BookServiceTests
{
    private readonly BookService _service = new(new InMemoryBookRepository());

    private static BookRequest Request(string title = "Dune", string? isbn = null) =>
        new() { Title = title, Author = "Frank Herbert", Isbn = isbn, PublishedYear = 1965 };

    [Fact]
    public async Task Create_removes_spaces_around_title_and_author()
    {
        var request = new BookRequest { Title = "  Dune ", Author = " Frank Herbert  ", PublishedYear = 1965 };

        var book = await _service.CreateAsync(request, default);

        Assert.Equal("Dune", book.Title);
        Assert.Equal("Frank Herbert", book.Author);
    }

    [Fact]
    public async Task Create_stores_an_empty_isbn_as_no_isbn() =>
        Assert.Null((await _service.CreateAsync(Request(isbn: ""), default)).Isbn);

    [Fact]
    public async Task Update_changes_the_book_and_keeps_its_id()
    {
        var book = await _service.CreateAsync(Request(), default);

        var updated = await _service.UpdateAsync(book.Id, Request("Dune Messiah"), default);

        Assert.Equal(book with { Title = "Dune Messiah" }, updated);
        Assert.Equal(updated, await _service.GetByIdAsync(book.Id, default));
    }

    [Fact]
    public async Task A_missing_book_gives_null_or_false()
    {
        Assert.Null(await _service.GetByIdAsync(1, default));
        Assert.Null(await _service.UpdateAsync(1, Request(), default));
        Assert.False(await _service.DeleteAsync(1, default));
    }

    private class InMemoryBookRepository : IBookRepository
    {
        private readonly Dictionary<int, Book> _books = [];

        public Task<List<Book>> GetAllAsync(CancellationToken cancellationToken) =>
            Task.FromResult(_books.Values.ToList());

        public Task<Book?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
            Task.FromResult(_books.GetValueOrDefault(id));

        public Task AddAsync(Book book, CancellationToken cancellationToken)
        {
            book.Id = _books.Count + 1;
            _books.Add(book.Id, book);
            return Task.CompletedTask;
        }

        public Task<bool> UpdateAsync(Book book, CancellationToken cancellationToken)
        {
            if (!_books.ContainsKey(book.Id))
            {
                return Task.FromResult(false);
            }

            _books[book.Id] = book;
            return Task.FromResult(true);
        }

        public Task<bool> DeleteAsync(int id, CancellationToken cancellationToken) =>
            Task.FromResult(_books.Remove(id));
    }
}
