using BooksApi.Data;
using BooksApi.Models;
using Microsoft.EntityFrameworkCore;

namespace BooksApi.Repositories;

public class BookRepository(BooksDbContext db) : IBookRepository
{
    public Task<List<Book>> GetAllAsync(CancellationToken cancellationToken) =>
        db.Books.AsNoTracking().OrderBy(b => b.Id).ToListAsync(cancellationToken);

    public Task<Book?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        db.Books.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

    public async Task AddAsync(Book book, CancellationToken cancellationToken)
    {
        db.Books.Add(book);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> UpdateAsync(Book book, CancellationToken cancellationToken)
    {
        var rows = await db.Books.Where(b => b.Id == book.Id).ExecuteUpdateAsync(set => set
            .SetProperty(b => b.Title, book.Title)
            .SetProperty(b => b.Author, book.Author)
            .SetProperty(b => b.Isbn, book.Isbn)
            .SetProperty(b => b.PublishedYear, book.PublishedYear), cancellationToken);

        return rows > 0;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken) =>
        await db.Books.Where(b => b.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;
}
