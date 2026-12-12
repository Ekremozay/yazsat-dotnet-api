namespace YazSat.Application.Common.Models;

public record PaginatedResult<T>(
    IEnumerable<T> Items,
    int TotalCount,
    int PageNumber,
    int PageSize)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasPreviousPage => PageNumber > 1;
    public bool HasNextPage => PageNumber < TotalPages;

    public static PaginatedResult<T> Create(IEnumerable<T> items, int total, int page, int size) =>
        new(items, total, page, size);
}

public record ApiResponse<T>(bool Success, string Message, T? Data = default, IEnumerable<string>? Errors = null)
{
    public static ApiResponse<T> Ok(T data, string message = "Basarili") => new(true, message, data);
    public static ApiResponse<T> Fail(string message, IEnumerable<string>? errors = null) => new(false, message, default, errors);
}
