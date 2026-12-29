namespace BooksApi.DTOs;

/// <param name="ExpiresIn">Seconds until the token stops working.</param>
public record TokenResponse(string AccessToken, string TokenType, int ExpiresIn);
