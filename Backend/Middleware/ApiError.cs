namespace DbptcSpms.Api.Exceptions;

public sealed record ApiError(
    DateTimeOffset Timestamp,
    int Status,
    string Error,
    string Message,
    string Path,
    IReadOnlyDictionary<string, string>? FieldErrors = null);
