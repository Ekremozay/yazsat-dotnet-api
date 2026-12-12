namespace YazSat.Application.Common.Models;
public record PagedResult<T>(IEnumerable<T> Items, int TotalCount, int PageNumber, int PageSize)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasPreviousPage => PageNumber > 1;
    public bool HasNextPage => PageNumber < TotalPages;
    public static PagedResult<T> Create(IEnumerable<T> items, int total, int page, int size) => new(items, total, page, size);
}
public record ApiResponse<T>(bool Success, string Message, T? Data = default, IEnumerable<string>? Errors = null)
{
    public static ApiResponse<T> Ok(T data, string message = "Islem basarili") => new(true, message, data);
    public static ApiResponse<T> Fail(string message, IEnumerable<string>? errors = null) => new(false, message, default, errors);
}
public record ApiResponse(bool Success, string Message, IEnumerable<string>? Errors = null)
{
    public static ApiResponse Ok(string message = "Islem basarili") => new(true, message);
    public static ApiResponse Fail(string message, IEnumerable<string>? errors = null) => new(false, message, errors);
}
