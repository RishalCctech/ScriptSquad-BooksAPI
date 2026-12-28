using System.ComponentModel.DataAnnotations;

namespace BooksApi.DTOs;

public class LoginRequest
{
    [Required, StringLength(100)]
    public string? Username { get; set; }

    [Required, StringLength(200)]
    public string? Password { get; set; }
}
