using System.ComponentModel.DataAnnotations;

namespace Web.Contracts;

public sealed class BookModel
{
    public string Id { get; set; } = "";

    [Required(ErrorMessage = "ISBN обов'язковий")]
    [StringLength(32, ErrorMessage = "ISBN до 32 символів")]
    public string Isbn { get; set; } = "";

    [Required(ErrorMessage = "Назва обов'язкова")]
    [StringLength(200, ErrorMessage = "Назва до 200 символів")]
    public string Title { get; set; } = "";

    [Range(1450, 2100, ErrorMessage = "Рік має бути в межах 1450-2100")]
    public int Year { get; set; } = 2024;
}

// Для обробки відповіді від API (400 Bad Request)
public sealed record ValidationProblemResponse(string? Title, Dictionary<string, string[]>? Errors);

// Для передачі результату від клієнта в компонент
public sealed record ApiResult(bool Ok, string? Message = null, Dictionary<string, string[]>? Errors = null);