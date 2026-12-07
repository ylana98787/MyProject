using System.Net;
using System.Net.Http.Json;
using Web.Contracts;

namespace Web.Services;

public sealed class BooksApiClient(HttpClient http)
{
    public async Task<List<BookModel>> ListAsync(CancellationToken ct = default)
{
    // Оскільки API повертає пагінацію { items, total }, ми читаємо її, а потім беремо лише список items
    var result = await http.GetFromJsonAsync<PagedResult<BookModel>>("api/books", ct);
    return result?.Items ?? [];
}

    public async Task<BookModel?> GetByIdAsync(string id, CancellationToken ct = default)
    {
        var response = await http.GetAsync($"api/books/{id}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<BookModel>(ct);
    }

    public Task<ApiResult> CreateAsync(BookModel m, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Post, "api/books", m, ct);

    public Task<ApiResult> UpdateAsync(BookModel m, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Put, $"api/books/{m.Id}", m, ct);

    private async Task<ApiResult> SendAsync(HttpMethod method, string url, BookModel model, CancellationToken ct)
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