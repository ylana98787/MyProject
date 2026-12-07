namespace Contracts;

public sealed record PagedResult<T>(List<T> Items, int Total);

public sealed record ValidationProblemResponse(string? Title, Dictionary<string, string[]>? Errors);
public sealed record ApiResult(bool Ok, string? Message = null, Dictionary<string, string[]>? Errors = null);