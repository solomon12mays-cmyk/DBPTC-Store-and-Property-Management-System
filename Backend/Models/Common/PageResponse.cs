namespace DbptcSpms.Api.Common;

public sealed record PageResponse<T>(
    IReadOnlyList<T> Content,
    int Page,
    int Size,
    long TotalElements,
    int TotalPages,
    bool First,
    bool Last)
{
    public static PageResponse<T> From(IReadOnlyList<T> items, int page, int size, long totalElements)
    {
        var totalPages = size <= 0 ? 0 : (int)Math.Ceiling((double)totalElements / size);
        return new PageResponse<T>(
            items,
            page,
            size,
            totalElements,
            totalPages,
            page <= 0,
            totalPages == 0 || page >= totalPages - 1);
    }
}
