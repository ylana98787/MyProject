using System.Net;
using System.Net.Http.Json;
using Contracts;

namespace Web.Services;

public sealed class BooksApiClient(HttpClient http)
{
   public async Task<List<BookDto>> ListAsync(string? search = null, CancellationToken ct = default)
{
    var url = "api/books";
    if (!string.IsNullOrWhiteSpace(search))
    {
        url += $"?search={Uri.EscapeDataString(search)}";
    }
    
    var result = await http.GetFromJsonAsync<PagedResult<BookDto>>(url, ct);
    return result?.Items ?? [];
}

    public async Task<BookDto?> GetByIdAsync(string id, CancellationToken ct = default)
    {
        var response = await http.GetAsync($"api/books/{id}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<BookDto>(ct);
    }

    public Task<ApiResult> CreateAsync(BookDto m, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Post, "api/books", m, ct);

    public Task<ApiResult> UpdateAsync(BookDto m, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Put, $"api/books/{m.Id}", m, ct);

    public async Task<ApiResult> DeleteAsync(string id, CancellationToken ct = default)
    {
        try
        {
            var response = await http.DeleteAsync($"api/books/{id}", ct);
            if (response.IsSuccessStatusCode) return new ApiResult(true);
            
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                return new ApiResult(false, "Запис не знайдено.");
                
            return new ApiResult(false, $"Помилка видалення: {(int)response.StatusCode}");
        }
        catch (HttpRequestException)
        {
            return new ApiResult(false, "API недоступний.");
        }
    }
    private async Task<ApiResult> SendAsync(HttpMethod method, string url, BookDto model, CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url) { Content = JsonContent.Create(model) };
            using var response = await http.SendAsync(request, ct);

            if (response.IsSuccessStatusCode) return new ApiResult(true);

            if (response.StatusCode == HttpStatusCode.NotFound)
                return new ApiResult(false, "Запис не знайдено.");

            if (response.StatusCode == HttpStatusCode.Conflict)
            {
                var text = await response.Content.ReadAsStringAsync(ct);
                return new ApiResult(false, "Конфлікт: така книга вже існує.");
            }

            if (response.StatusCode != HttpStatusCode.BadRequest)
                return new ApiResult(false, $"Сервер повернув {(int)response.StatusCode}.");

            var problem = await response.Content.ReadFromJsonAsync<ValidationProblemResponse>(ct);
            return new ApiResult(false, problem?.Title ?? "Дані не пройшли перевірку.", problem?.Errors);
        }
        catch (HttpRequestException)
        {
            return new ApiResult(false, "API недоступний. Перевірте, чи запущено src/Api.");
        }
    }
}