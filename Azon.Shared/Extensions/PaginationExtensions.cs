using Azon.Shared.Requests;
using Azon.Shared.Responses;

namespace Azon.Shared.Extensions;

public static class PaginationExtensions
{
    public static PagedResponse<T> ToPagedResponse<T>(
        this IQueryable<T> query,
        PaginationRequest request)
    {
        var totalCount = query.Count();

        var items = query
            .Skip(request.Skip)
            .Take(request.PageSize)
            .ToList();

        return new PagedResponse<T>
        {
            Items = items,
            Page = request.Page,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };
    }
}