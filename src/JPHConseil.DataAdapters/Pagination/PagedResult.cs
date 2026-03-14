namespace JPHConseil.DataAdapters
{
    public class PagedResult<T>
    {
        public IEnumerable<T> Items      { get; init; } = [];
        public int            PageNumber { get; init; }
        public int            PageSize   { get; init; }
        public long?          TotalCount { get; init; }
        public int? TotalPages => TotalCount.HasValue
            ? (int)Math.Ceiling((double)TotalCount.Value / PageSize)
            : null;
    }
}
