namespace DbptcSpms.Api.Common;

public sealed record ApiResponse<T>(
    bool Success,
    string Message,
    T? Data,
    DateTimeOffset Timestamp)
{
    public static ApiResponse<T> Ok(T data, string message = "Success") =>
        new(true, message, data, DateTimeOffset.UtcNow);

    public static ApiResponse<object?> MessageOnly(string message) =>
        new(true, message, null, DateTimeOffset.UtcNow);
}
