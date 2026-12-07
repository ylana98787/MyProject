using System.ComponentModel.DataAnnotations;

namespace Contracts;

public sealed class BookDto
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

    public bool IsIssued { get; set; } = false;
}