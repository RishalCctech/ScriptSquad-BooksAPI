namespace BooksApi.DTOs;

public record BookResponse(int Id, string Title, string Author, string? Isbn, int PublishedYear);
