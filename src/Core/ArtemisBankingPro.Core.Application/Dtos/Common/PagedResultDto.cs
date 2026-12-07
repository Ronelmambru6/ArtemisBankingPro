namespace ArtemisBankingPro.Core.Application.Dtos.Common;

public class PagedResultDto<T>
{
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalRecords { get; init; }
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalRecords / (double)PageSize);
    public IReadOnlyList<T> Data { get; init; } = [];
}
