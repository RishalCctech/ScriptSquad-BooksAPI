using BooksApi.DTOs;

namespace BooksApi.Services;

public interface IBookService
{
    Task<List<BookResponse>> GetAllAsync(CancellationToken cancellationToken);

    /// <summary>Returns null if no book has this id.</summary>
    Task<BookResponse?> GetByIdAsync(int id, CancellationToken cancellationToken);

    Task<BookResponse> CreateAsync(BookRequest request, CancellationToken cancellationToken);

    /// <summary>Returns null if no book has this id.</summary>
    Task<BookResponse?> UpdateAsync(int id, BookRequest request, CancellationToken cancellationToken);

    /// <summary>Returns false if no book has this id.</summary>
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken);
}
