using System.ComponentModel.DataAnnotations;

namespace BooksApi.DTOs;

public class BookRequest : IValidatableObject
{
    [Required, StringLength(200)]
    public string? Title { get; set; }

    [Required, StringLength(200)]
    public string? Author { get; set; }

    [RegularExpression("^(?:[0-9]-?){9}[0-9X]$|^(?:[0-9]-?){12}[0-9]$",
        ErrorMessage = "Isbn must have 10 or 13 digits. Hyphens are allowed.")]
    public string? Isbn { get; set; }

    // Nullable so that a missing year is reported as an error instead of becoming 0.
    [Required]
    public int? PublishedYear { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        // Next year is allowed because books are announced before they are published.
        var latest = DateTime.UtcNow.Year + 1;

        if (PublishedYear < 1 || PublishedYear > latest)
        {
            yield return new ValidationResult(
                $"PublishedYear must be between 1 and {latest}.", [nameof(PublishedYear)]);
        }
    }
}
