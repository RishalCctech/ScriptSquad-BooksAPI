using BooksApi.Models;

namespace BooksApi.Repositories;

public interface IBookRepository
{
    Task<List<Book>> GetAllAsync(CancellationToken cancellationToken);
    Task<Book?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task AddAsync(Book book, CancellationToken cancellationToken);

    /// <summary>Returns false if no book has this id.</summary>
    Task<bool> UpdateAsync(Book book, CancellationToken cancellationToken);

    /// <summary>Returns false if no book has this id.</summary>
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken);
}
