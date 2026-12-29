using System.Collections.Generic;

namespace Orders.Application.Contracts
{
    public class PagedResponse<T>
    {
        public required List<T> Items { get; init; }
        public required int Page { get; init; }
        public required int PageSize { get; init; }
        public required int TotalCount { get; init; }
    }
}
