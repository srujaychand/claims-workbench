namespace ClaimsWorkbench.Api.Common.Paging;

/// <summary>Paged list shape from the contract: <c>{ items, page, pageSize, totalCount }</c>. Page starts at 1.</summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);

public static class Paging
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
}
